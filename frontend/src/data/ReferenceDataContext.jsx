import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react'
import { api } from '../api/client.js'

const ReferenceDataContext = createContext(null)

/**
 * Accounts and categories are needed on almost every page and in the quick-add modal, so they are loaded once.
 * `version` changes whenever transactions change, so pages can refetch their own data.
 */
export function ReferenceDataProvider({ children }) {
  const [accounts, setAccounts] = useState(null)
  const [categories, setCategories] = useState(null)
  const [version, setVersion] = useState(0)

  const reloadAccounts = useCallback(() => api.get('/api/accounts').then(setAccounts), [])
  const reloadCategories = useCallback(() => api.get('/api/categories?includeArchived=true').then(setCategories), [])

  useEffect(() => {
    reloadAccounts().catch(() => setAccounts([]))
    reloadCategories().catch(() => setCategories([]))
  }, [reloadAccounts, reloadCategories])

  const notifyTransactionsChanged = useCallback(() => {
    setVersion((v) => v + 1)
    reloadAccounts().catch(() => {})
  }, [reloadAccounts])

  const value = useMemo(
    () => ({
      accounts: accounts ?? [],
      categories: categories ?? [],
      loaded: accounts !== null && categories !== null,
      activeAccounts: (accounts ?? []).filter((a) => !a.isArchived),
      version,
      reloadAccounts,
      reloadCategories,
      notifyTransactionsChanged,
    }),
    [accounts, categories, version, reloadAccounts, reloadCategories, notifyTransactionsChanged],
  )
  return <ReferenceDataContext.Provider value={value}>{children}</ReferenceDataContext.Provider>
}

export function useReferenceData() {
  const ctx = useContext(ReferenceDataContext)
  if (!ctx) throw new Error('useReferenceData must be used inside ReferenceDataProvider')
  return ctx
}
