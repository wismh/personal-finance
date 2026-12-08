import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { api, refreshSession, setAccessToken, setAuthLostHandler } from '../api/client'
import type { AuthResponse, RegisterRequest, User, UserSettings } from '../api/types'
import { useTheme } from '../theme/ThemeContext'

type AuthState =
  | { status: 'loading'; user: null }
  | { status: 'anonymous'; user: null }
  | { status: 'authenticated'; user: User }

export type AuthContextValue = AuthState & {
  login: (email: string, password: string) => Promise<void>
  register: (payload: RegisterRequest) => Promise<void>
  logout: () => Promise<void>
  updateSettings: (settings: UserSettings) => Promise<User>
}

const AuthContext = createContext<AuthContextValue | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [state, setState] = useState<AuthState>({ status: 'loading', user: null })
  const { setTheme } = useTheme()

  const applySession = useCallback(
    (data: AuthResponse) => {
      setAccessToken(data.accessToken)
      setState({ status: 'authenticated', user: data.user })
      setTheme(data.user.settings.theme)
    },
    [setTheme],
  )

  useEffect(() => {
    setAuthLostHandler(() => setState({ status: 'anonymous', user: null }))
    let cancelled = false
    // Restore the session from the refresh cookie on page load.
    refreshSession()
      .then((data) => !cancelled && applySession(data))
      .catch(() => !cancelled && setState({ status: 'anonymous', user: null }))
    return () => {
      cancelled = true
    }
  }, [applySession])

  const login = useCallback(
    async (email: string, password: string) =>
      applySession(await api.post<AuthResponse>('/api/auth/login', { email, password }, { auth: false })),
    [applySession],
  )

  const register = useCallback(
    async (payload: RegisterRequest) =>
      applySession(await api.post<AuthResponse>('/api/auth/register', payload, { auth: false })),
    [applySession],
  )

  const logout = useCallback(async () => {
    try {
      await api.post('/api/auth/logout', undefined, { auth: false })
    } finally {
      setAccessToken(null)
      setState({ status: 'anonymous', user: null })
    }
  }, [])

  const updateSettings = useCallback(
    async (settings: UserSettings) => {
      const user = await api.put<User>('/api/me/settings', settings)
      setState({ status: 'authenticated', user })
      setTheme(user.settings.theme)
      return user
    },
    [setTheme],
  )

  const value = useMemo<AuthContextValue>(
    () => ({ ...state, login, register, logout, updateSettings }),
    [state, login, register, logout, updateSettings],
  )
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider')
  return ctx
}

/** The signed-in user; only for components rendered behind RequireAuth. */
export function useUser(): User {
  const { user } = useAuth()
  if (!user) throw new Error('useUser must be used behind RequireAuth')
  return user
}
