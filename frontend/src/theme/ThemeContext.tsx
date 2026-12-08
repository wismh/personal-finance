import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'

export type ColorTheme = 'light' | 'dark'

interface ThemeContextValue {
  theme: ColorTheme
  /** Applies 'light' or 'dark'; any other value (such as 'system') is ignored. */
  setTheme: (value: string) => void
  toggleTheme: () => void
}

const ThemeContext = createContext<ThemeContextValue | null>(null)

function isColorTheme(value: unknown): value is ColorTheme {
  return value === 'light' || value === 'dark'
}

function initialTheme(): ColorTheme {
  const saved = localStorage.getItem('theme')
  if (isColorTheme(saved)) return saved
  return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light'
}

export function ThemeProvider({ children }: { children: ReactNode }) {
  const [theme, setThemeState] = useState<ColorTheme>(initialTheme)

  useEffect(() => {
    document.documentElement.dataset.theme = theme
    localStorage.setItem('theme', theme)
  }, [theme])

  const setTheme = useCallback((value: string) => {
    if (isColorTheme(value)) setThemeState(value)
  }, [])
  const toggleTheme = useCallback(() => setThemeState((t) => (t === 'dark' ? 'light' : 'dark')), [])

  const value = useMemo(() => ({ theme, setTheme, toggleTheme }), [theme, setTheme, toggleTheme])
  return <ThemeContext.Provider value={value}>{children}</ThemeContext.Provider>
}

export function useTheme(): ThemeContextValue {
  const ctx = useContext(ThemeContext)
  if (!ctx) throw new Error('useTheme must be used inside ThemeProvider')
  return ctx
}
