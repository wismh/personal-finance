import type { Account, SaveTransactionRequest, Transaction, TransactionType } from '../../api/types'
import { todayIso } from '../../utils/dates'
import { parseAmount } from '../../utils/format'

/** Form state: every field is the raw text of its input. */
export interface TransactionFormState {
  type: TransactionType
  amount: string
  accountId: string
  toAccountId: string
  toAmount: string
  categoryId: string
  date: string
  description: string
}

export type TransactionFormErrors = Partial<Record<keyof TransactionFormState, string>>

export const TYPES: { value: TransactionType; label: string }[] = [
  { value: 'Expense', label: 'Витрата' },
  { value: 'Income', label: 'Дохід' },
  { value: 'Transfer', label: 'Переказ' },
]

export function initialState(
  initial: Transaction | null | undefined,
  accounts: Account[],
  defaultAccountId?: string,
): TransactionFormState {
  if (initial) {
    return {
      type: initial.type,
      amount: String(initial.amount).replace('.', ','),
      accountId: initial.accountId,
      toAccountId: initial.toAccountId ?? '',
      toAmount: initial.toAmount != null && initial.currency !== initial.toCurrency ? String(initial.toAmount).replace('.', ',') : '',
      categoryId: initial.categoryId ?? '',
      date: initial.date,
      description: initial.description ?? '',
    }
  }
  const active = accounts.filter((a) => !a.isArchived)
  return {
    type: 'Expense',
    amount: '',
    accountId: defaultAccountId ?? active[0]?.id ?? '',
    toAccountId: active.find((a) => a.id !== (defaultAccountId ?? active[0]?.id))?.id ?? '',
    toAmount: '',
    categoryId: '',
    date: todayIso(),
    description: '',
  }
}

/** Client-side checks mirroring the API, so most mistakes are caught without a round trip. */
export function validateTransaction(form: TransactionFormState, accountsById: Map<string, Account>): TransactionFormErrors {
  const errors: TransactionFormErrors = {}
  const amount = parseAmount(form.amount)
  if (!form.amount || Number.isNaN(amount)) errors.amount = 'Вкажіть суму'
  else if (amount <= 0) errors.amount = 'Сума має бути більшою за нуль'
  if (!form.accountId) errors.accountId = 'Оберіть рахунок'
  if (!form.date) errors.date = 'Вкажіть дату'
  if (form.type === 'Transfer') {
    if (!form.toAccountId) errors.toAccountId = 'Оберіть рахунок зарахування'
    else if (form.toAccountId === form.accountId) errors.toAccountId = 'Оберіть різні рахунки для переказу'
    const from = accountsById.get(form.accountId)
    const to = accountsById.get(form.toAccountId)
    if (from && to && from.currency !== to.currency) {
      const toAmount = parseAmount(form.toAmount)
      if (!form.toAmount || Number.isNaN(toAmount) || toAmount <= 0) errors.toAmount = 'Вкажіть суму зарахування'
    }
  } else if (!form.categoryId) {
    errors.categoryId = 'Оберіть категорію'
  }
  return errors
}

export function toPayload(form: TransactionFormState, accountsById: Map<string, Account>): SaveTransactionRequest {
  const isTransfer = form.type === 'Transfer'
  const from = accountsById.get(form.accountId)
  const to = accountsById.get(form.toAccountId)
  const crossCurrency = isTransfer && !!from && !!to && from.currency !== to.currency
  return {
    type: form.type,
    accountId: form.accountId,
    toAccountId: isTransfer ? form.toAccountId : null,
    categoryId: isTransfer ? null : form.categoryId,
    amount: parseAmount(form.amount),
    toAmount: crossCurrency ? parseAmount(form.toAmount) : null,
    date: form.date,
    description: form.description.trim() || null,
  }
}
