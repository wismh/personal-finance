import { createContext, useContext, useMemo, useState } from 'react'
import { currentMonth } from '../utils/dates.js'

const PeriodContext = createContext(null)
const KEY = 'selectedMonth'

/** The month picked in the top bar; shared by the dashboard, budgets and analytics. */
export function PeriodProvider({ children }) {
  const [month, setMonthState] = useState(() => sessionStorage.getItem(KEY) ?? currentMonth())
  const value = useMemo(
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

export function usePeriod() {
  const ctx = useContext(PeriodContext)
  if (!ctx) throw new Error('usePeriod must be used inside PeriodProvider')
  return ctx
}
