import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { api } from '../api/client'
import type { Account, Category } from '../api/types'

interface ReferenceDataContextValue {
  accounts: Account[]
  categories: Category[]
  loaded: boolean
  activeAccounts: Account[]
  /** Changes whenever transactions change, so pages can refetch their own data. */
  version: number
  reloadAccounts: () => Promise<void>
  reloadCategories: () => Promise<void>
  notifyTransactionsChanged: () => void
}

const ReferenceDataContext = createContext<ReferenceDataContextValue | null>(null)

/**
 * Accounts and categories are needed on almost every page and in the quick-add modal, so they are loaded once.
 * `version` changes whenever transactions change, so pages can refetch their own data.
 */
export function ReferenceDataProvider({ children }: { children: ReactNode }) {
  const [accounts, setAccounts] = useState<Account[] | null>(null)
  const [categories, setCategories] = useState<Category[] | null>(null)
  const [version, setVersion] = useState(0)

  const reloadAccounts = useCallback(() => api.get<Account[]>('/api/accounts').then(setAccounts), [])
  const reloadCategories = useCallback(
    () => api.get<Category[]>('/api/categories?includeArchived=true').then(setCategories),
    [],
  )

  useEffect(() => {
    reloadAccounts().catch(() => setAccounts([]))
    reloadCategories().catch(() => setCategories([]))
  }, [reloadAccounts, reloadCategories])

  const notifyTransactionsChanged = useCallback(() => {
    setVersion((v) => v + 1)
    reloadAccounts().catch(() => {})
  }, [reloadAccounts])

  const value = useMemo<ReferenceDataContextValue>(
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

export function useReferenceData(): ReferenceDataContextValue {
  const ctx = useContext(ReferenceDataContext)
  if (!ctx) throw new Error('useReferenceData must be used inside ReferenceDataProvider')
  return ctx
}
