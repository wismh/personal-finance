// Thin wrapper over fetch: in-memory access token, refresh via httpOnly cookie, ProblemDetails errors.
import type { AuthResponse, ProblemDetails } from './types'

const BASE_URL: string = import.meta.env.VITE_API_URL ?? ''

let accessToken: string | null = null
let refreshPromise: Promise<AuthResponse> | null = null
let authLostHandler: () => void = () => {}

export function setAccessToken(token: string | null): void {
  accessToken = token
}

export function getAccessToken(): string | null {
  return accessToken
}

/** Called when the session cannot be restored (refresh failed); the app should show the login page. */
export function setAuthLostHandler(handler: () => void): void {
  authLostHandler = handler
}

interface ApiErrorInit {
  status: number
  title?: string
  detail?: string
  errors?: Record<string, string[]>
  problem?: ProblemDetails | null
}

export class ApiError extends Error {
  readonly status: number
  readonly title: string | undefined
  readonly detail: string | undefined
  readonly errors: Record<string, string[]>
  readonly problem: ProblemDetails | null | undefined

  constructor({ status, title, detail, errors, problem }: ApiErrorInit) {
    super(detail || title || defaultMessage(status))
    this.name = 'ApiError'
    this.status = status
    this.title = title
    this.detail = detail
    this.errors = errors ?? {}
    this.problem = problem
  }

  /** First message for a field from a validation ProblemDetails, if any. */
  fieldError(field: string): string | undefined {
    return this.errors[field]?.[0]
  }
}

function defaultMessage(status: number): string {
  if (status === 0) return 'Немає зʼєднання з сервером'
  if (status === 401) return 'Потрібно увійти знову'
  if (status === 403) return 'Недостатньо прав'
  if (status === 404) return 'Не знайдено'
  if (status === 429) return 'Забагато запитів, спробуйте пізніше'
  if (status >= 500) return 'Помилка сервера, спробуйте пізніше'
  return 'Щось пішло не так'
}

export async function parseError(response: Response): Promise<ApiError> {
  let problem: ProblemDetails | null = null
  const type = response.headers.get('content-type') ?? ''
  if (type.includes('json')) {
    try {
      problem = (await response.json()) as ProblemDetails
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

export interface RequestOptions {
  method?: string
  body?: unknown
  headers?: Record<string, string>
  signal?: AbortSignal
  /** Send the access token and refresh it on 401 (default true). */
  auth?: boolean
}

async function send(path: string, { method = 'GET', body, headers = {}, signal, auth = true }: RequestOptions) {
  const requestHeaders: Record<string, string> = { ...headers }
  const init: RequestInit = { method, headers: requestHeaders, credentials: 'include', signal }
  if (body instanceof FormData) {
    init.body = body
  } else if (body !== undefined) {
    requestHeaders['Content-Type'] = 'application/json'
    init.body = JSON.stringify(body)
  }
  if (auth && accessToken) requestHeaders.Authorization = `Bearer ${accessToken}`
  try {
    return await fetch(`${BASE_URL}${path}`, init)
  } catch (err) {
    if (err instanceof Error && err.name === 'AbortError') throw err
    throw new ApiError({ status: 0 })
  }
}

async function requestRefresh(): Promise<AuthResponse> {
  const response = await send('/api/auth/refresh', { method: 'POST', auth: false })
  if (!response.ok) throw await parseError(response)
  const data = (await response.json()) as AuthResponse
  setAccessToken(data.accessToken)
  return data
}

/**
 * Exchanges the refresh cookie for a new access token. Concurrent callers share one request,
 * because the server rotates the cookie and treats a second use of the old one as token theft.
 */
export function refreshSession(): Promise<AuthResponse> {
  if (!refreshPromise) {
    refreshPromise = requestRefresh()
      .catch(async (err: unknown) => {
        // Another tab may have rotated the cookie a moment ago: retry once with the new cookie.
        if (!(err instanceof ApiError) || err.status !== 401) throw err
        await new Promise((r) => setTimeout(r, 300))
        return requestRefresh()
      })
      .finally(() => {
        refreshPromise = null
      })
  }
  return refreshPromise
}

/** Sends a request (refreshing the session once on 401) and returns the successful response. */
export async function apiFetchRaw(path: string, options: RequestOptions = {}): Promise<Response> {
  const { auth = true } = options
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
  return response
}

/** Like {@link apiFetchRaw}, but returns the parsed body: JSON, text, or null for 204. */
export async function apiFetch<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const response = await apiFetchRaw(path, options)
  if (response.status === 204) return null as T
  const type = response.headers.get('content-type') ?? ''
  return (type.includes('json') ? response.json() : response.text()) as Promise<T>
}

type Options = Omit<RequestOptions, 'method' | 'body'>

export const api = {
  get: <T>(path: string, options?: Options) => apiFetch<T>(path, { ...options, method: 'GET' }),
  post: <T = void>(path: string, body?: unknown, options?: Options) =>
    apiFetch<T>(path, { ...options, method: 'POST', body }),
  put: <T = void>(path: string, body?: unknown, options?: Options) =>
    apiFetch<T>(path, { ...options, method: 'PUT', body }),
  patch: <T = void>(path: string, body?: unknown, options?: Options) =>
    apiFetch<T>(path, { ...options, method: 'PATCH', body }),
  delete: <T = void>(path: string, options?: Options) => apiFetch<T>(path, { ...options, method: 'DELETE' }),
}

export type QueryValue = string | number | boolean | null | undefined

/** Builds a query string, skipping empty values. */
export function toQuery(params: Record<string, QueryValue>): string {
  const search = new URLSearchParams()
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && value !== '') search.set(key, String(value))
  }
  const s = search.toString()
  return s ? `?${s}` : ''
}

/** User-facing message for anything a request can throw. */
export function errorMessage(err: unknown, fallback = 'Щось пішло не так'): string {
  return err instanceof Error && err.message ? err.message : fallback
}

/** Per-field messages of a validation ProblemDetails; empty for any other error. */
export function validationErrors(err: unknown): Record<string, string[]> {
  return err instanceof ApiError ? err.errors : {}
}
