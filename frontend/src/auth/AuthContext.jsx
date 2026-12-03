import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react'
import { api, refreshSession, setAccessToken, setAuthLostHandler } from '../api/client.js'
import { useTheme } from '../theme/ThemeContext.jsx'

const AuthContext = createContext(null)

export function AuthProvider({ children }) {
  const [state, setState] = useState({ status: 'loading', user: null })
  const { setTheme } = useTheme()

  const applySession = useCallback(
    (data) => {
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
    async (email, password) => applySession(await api.post('/api/auth/login', { email, password }, { auth: false })),
    [applySession],
  )

  const register = useCallback(
    async (payload) => applySession(await api.post('/api/auth/register', payload, { auth: false })),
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
    async (settings) => {
      const user = await api.put('/api/me/settings', settings)
      setState({ status: 'authenticated', user })
      setTheme(user.settings.theme)
      return user
    },
    [setTheme],
  )

  const value = useMemo(
    () => ({ ...state, login, register, logout, updateSettings }),
    [state, login, register, logout, updateSettings],
  )
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider')
  return ctx
}
