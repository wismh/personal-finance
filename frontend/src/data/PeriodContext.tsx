import { createContext, useContext, useMemo, useState, type ReactNode } from 'react'
import { currentMonth } from '../utils/dates'

interface PeriodContextValue {
  /** "YYYY-MM" */
  month: string
  setMonth: (month: string) => void
}

const PeriodContext = createContext<PeriodContextValue | null>(null)
const KEY = 'selectedMonth'

/** The month picked in the top bar; shared by the dashboard, budgets and analytics. */
export function PeriodProvider({ children }: { children: ReactNode }) {
  const [month, setMonthState] = useState(() => sessionStorage.getItem(KEY) ?? currentMonth())
  const value = useMemo<PeriodContextValue>(
    () => ({
      month,
      setMonth: (m) => {
        sessionStorage.setItem(KEY, m)
        setMonthState(m)
      },
    }),
    [month],
  )
  return <PeriodContext.Provider value={value}>{children}</PeriodContext.Provider>
}

export function usePeriod(): PeriodContextValue {
  const ctx = useContext(PeriodContext)
  if (!ctx) throw new Error('usePeriod must be used inside PeriodProvider')
  return ctx
}
