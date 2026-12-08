import { afterEach, beforeEach, describe, expect, it, vi, type Mock } from 'vitest'
import { ApiError, api, getAccessToken, setAccessToken, setAuthLostHandler, toQuery } from './client'

type FetchInit = RequestInit & { headers: Record<string, string> }

function json(status: number, body: unknown, headers: Record<string, string> = {}) {
  return new Response(body === undefined ? null : JSON.stringify(body), {
    status,
    headers: { 'content-type': status >= 400 ? 'application/problem+json' : 'application/json', ...headers },
  })
}

describe('api client', () => {
  let fetchMock: Mock<(url: string, init: FetchInit) => Promise<Response>>

  beforeEach(() => {
    fetchMock = vi.fn()
    vi.stubGlobal('fetch', fetchMock)
    setAccessToken('old-token')
    setAuthLostHandler(() => {})
  })

  afterEach(() => {
    vi.unstubAllGlobals()
    setAccessToken(null)
  })

  it('sends the access token and cookies', async () => {
    fetchMock.mockResolvedValueOnce(json(200, { ok: true }))

    const data = await api.get('/api/me')

    expect(data).toEqual({ ok: true })
    const [url, init] = fetchMock.mock.calls[0]!
    expect(url).toBe('/api/me')
    expect(init.headers.Authorization).toBe('Bearer old-token')
    expect(init.credentials).toBe('include')
  })

  it('refreshes the access token on 401 and repeats the request', async () => {
    fetchMock
      .mockResolvedValueOnce(json(401, { title: 'Unauthorized' }))
      .mockResolvedValueOnce(json(200, { accessToken: 'new-token', user: {} }))
      .mockResolvedValueOnce(json(200, { id: 1 }))

    const data = await api.get('/api/accounts')

    expect(data).toEqual({ id: 1 })
    expect(fetchMock.mock.calls[1]?.[0]).toBe('/api/auth/refresh')
    expect(fetchMock.mock.calls[2]?.[1].headers.Authorization).toBe('Bearer new-token')
    expect(getAccessToken()).toBe('new-token')
  })

  it('shares one refresh between concurrent 401 responses', async () => {
    let refreshCalls = 0
    fetchMock.mockImplementation(async (url, init) => {
      if (url === '/api/auth/refresh') {
        refreshCalls++
        await new Promise((r) => setTimeout(r, 5))
        return json(200, { accessToken: 'new-token' })
      }
      return init.headers.Authorization === 'Bearer new-token' ? json(200, { url }) : json(401, {})
    })

    const results = await Promise.all([api.get('/api/a'), api.get('/api/b')])

    expect(results).toEqual([{ url: '/api/a' }, { url: '/api/b' }])
    expect(refreshCalls).toBe(1)
  })

  it('reports a lost session when refresh fails', async () => {
    const lost = vi.fn()
    setAuthLostHandler(lost)
    fetchMock.mockImplementation(async (url) =>
      url === '/api/auth/refresh' ? json(401, { detail: 'Сесія завершилась' }) : json(401, {}),
    )

    await expect(api.get('/api/accounts')).rejects.toMatchObject({ status: 401 })
    expect(lost).toHaveBeenCalledOnce()
    expect(getAccessToken()).toBeNull()
  })

  it('turns ProblemDetails into ApiError with field errors', async () => {
    fetchMock.mockResolvedValueOnce(
      json(400, {
        title: 'Помилка валідації',
        status: 400,
        errors: { amount: ['Сума має бути більшою за нуль'], toAccountId: ['Оберіть різні рахунки'] },
      }),
    )

    const error = await api.post('/api/transactions', {}).catch((e) => e)

    expect(error).toBeInstanceOf(ApiError)
    expect(error.status).toBe(400)
    expect(error.message).toBe('Сума має бути більшою за нуль')
    expect(error.fieldError('toAccountId')).toBe('Оберіть різні рахунки')
  })

  it('uses detail from ProblemDetails as the message', async () => {
    fetchMock.mockResolvedValueOnce(json(409, { title: 'Конфлікт', detail: 'Користувач вже існує' }))

    await expect(api.post('/api/auth/register', {}, { auth: false })).rejects.toThrow('Користувач вже існує')
  })

  it('reports network failures as status 0', async () => {
    fetchMock.mockRejectedValueOnce(new TypeError('Failed to fetch'))

    await expect(api.get('/api/me')).rejects.toMatchObject({ status: 0, message: 'Немає зʼєднання з сервером' })
  })

  it('builds query strings without empty values', () => {
    expect(toQuery({ a: 1, b: '', c: null, d: 'x y' })).toBe('?a=1&d=x+y')
    expect(toQuery({})).toBe('')
  })
})
