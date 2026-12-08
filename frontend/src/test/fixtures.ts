import type { Account, Category } from '../api/types'

/** A full Account with test defaults; pass only the fields the test cares about. */
export function account(fields: Partial<Account> & Pick<Account, 'id' | 'name'>): Account {
  return {
    type: 'DebitCard',
    currency: 'UAH',
    initialBalance: 0,
    balance: 0,
    isArchived: false,
    hasTransactions: false,
    ...fields,
  }
}

/** A full Category with test defaults. */
export function category(fields: Partial<Category> & Pick<Category, 'id' | 'name'>): Category {
  return { type: 'Expense', icon: '', color: '#888888', isArchived: false, ...fields }
}
