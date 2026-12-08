import type { AccountType } from '../api/types'

export const ACCOUNT_TYPES: { value: AccountType; label: string }[] = [
  { value: 'DebitCard', label: 'Дебетова картка' },
  { value: 'CreditCard', label: 'Кредитна картка' },
  { value: 'Cash', label: 'Готівка' },
  { value: 'Savings', label: 'Депозит / накопичення' },
]

export const accountTypeLabel = (type: AccountType): string => ACCOUNT_TYPES.find((t) => t.value === type)?.label ?? type
