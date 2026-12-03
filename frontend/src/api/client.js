// Thin wrapper over fetch: in-memory access token, refresh via httpOnly cookie, ProblemDetails errors.
const BASE_URL = import.meta.env.VITE_API_URL ?? ''

let accessToken = null
let refreshPromise = null
let authLostHandler = () => {}

export function setAccessToken(token) {
  accessToken = token
}

export function getAccessToken() {
  return accessToken
}

/** Called when the session cannot be restored (refresh failed); the app should show the login page. */
export function setAuthLostHandler(handler) {
  authLostHandler = handler
}

export class ApiError extends Error {
  constructor({ status, title, detail, errors, problem }) {
    super(detail || title || defaultMessage(status))
    this.name = 'ApiError'
    this.status = status
    this.title = title
    this.detail = detail
    this.errors = errors ?? {}
    this.problem = problem
  }

  /** First message for a field from a validation ProblemDetails, if any. */
  fieldError(field) {
    return this.errors[field]?.[0]
  }
}

function defaultMessage(status) {
  if (status === 0) return 'Немає зʼєднання з сервером'
  if (status === 401) return 'Потрібно увійти знову'
  if (status === 403) return 'Недостатньо прав'
  if (status === 404) return 'Не знайдено'
  if (status === 429) return 'Забагато запитів, спробуйте пізніше'
  if (status >= 500) return 'Помилка сервера, спробуйте пізніше'
  return 'Щось пішло не так'
}

export async function parseError(response) {
  let problem = null
  const type = response.headers.get('content-type') ?? ''
  if (type.includes('json')) {
    try {
      problem = await response.json()
    } catch {
      problem = null
    }
  }
  const errors = problem?.errors ?? {}
  const firstFieldError = Object.values(errors)[0]?.[0]
  return new ApiError({
    status: response.status,
    title: problem?.title,
    detail: problem?.detail ?? firstFieldError,
    errors,
    problem,
  })
}

async function send(path, { method = 'GET', body, headers = {}, signal, auth = true }) {
  const init = { method, headers: { ...headers }, credentials: 'include', signal }
  if (body instanceof FormData) {
    init.body = body
  } else if (body !== undefined) {
    init.headers['Content-Type'] = 'application/json'
    init.body = JSON.stringify(body)
  }
  if (auth && accessToken) init.headers.Authorization = `Bearer ${accessToken}`
  try {
    return await fetch(`${BASE_URL}${path}`, init)
  } catch (err) {
    if (err?.name === 'AbortError') throw err
    throw new ApiError({ status: 0 })
  }
}

async function requestRefresh() {
  const response = await send('/api/auth/refresh', { method: 'POST', auth: false })
  if (!response.ok) throw await parseError(response)
  const data = await response.json()
  setAccessToken(data.accessToken)
  return data
}

/**
 * Exchanges the refresh cookie for a new access token. Concurrent callers share one request,
 * because the server rotates the cookie and treats a second use of the old one as token theft.
 */
export function refreshSession() {
  if (!refreshPromise) {
    refreshPromise = requestRefresh()
      .catch(async (err) => {
        // Another tab may have rotated the cookie a moment ago: retry once with the new cookie.
        if (err.status !== 401) throw err
        await new Promise((r) => setTimeout(r, 300))
        return requestRefresh()
      })
      .finally(() => {
        refreshPromise = null
      })
  }
  return refreshPromise
}

export async function apiFetch(path, options = {}) {
  const { raw = false, auth = true } = options
  let response = await send(path, options)

  if (response.status === 401 && auth) {
    try {
      await refreshSession()
    } catch (err) {
      setAccessToken(null)
      authLostHandler()
      throw err instanceof ApiError ? err : new ApiError({ status: 401 })
    }
    response = await send(path, options)
  }

  if (!response.ok) throw await parseError(response)
  if (raw) return response
  if (response.status === 204) return null
  const type = response.headers.get('content-type') ?? ''
  return type.includes('json') ? response.json() : response.text()
}

export const api = {
  get: (path, options) => apiFetch(path, { ...options, method: 'GET' }),
  post: (path, body, options) => apiFetch(path, { ...options, method: 'POST', body }),
  put: (path, body, options) => apiFetch(path, { ...options, method: 'PUT', body }),
  patch: (path, body, options) => apiFetch(path, { ...options, method: 'PATCH', body }),
  delete: (path, options) => apiFetch(path, { ...options, method: 'DELETE' }),
}

/** Builds a query string, skipping empty values. */
export function toQuery(params) {
  const search = new URLSearchParams()
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && value !== '') search.set(key, value)
  }
  const s = search.toString()
  return s ? `?${s}` : ''
}
