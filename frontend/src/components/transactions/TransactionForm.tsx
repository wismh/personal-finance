import { useMemo, useState, type FormEvent } from 'react'
import { ApiError } from '../../api/client'
import type { Account, Category, SaveTransactionRequest, Transaction, TransactionType } from '../../api/types'
import {
  TYPES,
  initialState,
  toPayload,
  validateTransaction,
  type TransactionFormState,
} from './transactionFormLogic'
import { getRecentCategoryIds } from './recentCategories'
import styles from './TransactionForm.module.css'

interface TransactionFormProps {
  id?: string
  accounts: Account[]
  categories: Category[]
  initial?: Transaction | null
  defaultAccountId?: string
  onSubmit: (payload: SaveTransactionRequest) => Promise<void>
}

/** Client errors are one message per field; server validation errors arrive as arrays. */
type FieldErrors = Partial<Record<string, string | string[]>>

export default function TransactionForm({
  id = 'transaction-form',
  accounts,
  categories,
  initial,
  defaultAccountId,
  onSubmit,
}: TransactionFormProps) {
  const [form, setForm] = useState(() => initialState(initial, accounts, defaultAccountId))
  const [errors, setErrors] = useState<FieldErrors>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const accountsById = useMemo(() => new Map(accounts.map((a) => [a.id, a])), [accounts])
  // Archived accounts and categories stay selectable only if the edited operation already uses them.
  const selectableAccounts = accounts.filter((a) => !a.isArchived || a.id === initial?.accountId || a.id === initial?.toAccountId)
  const categoryType = form.type === 'Income' ? 'Income' : 'Expense'
  const selectableCategories = categories.filter(
    (c) => c.type === categoryType && (!c.isArchived || c.id === initial?.categoryId),
  )
  const recent = useMemo(() => {
    const byId = new Map(selectableCategories.map((c) => [c.id, c]))
    return getRecentCategoryIds()
      .map((cid) => byId.get(cid))
      .filter((c): c is Category => c !== undefined)
      .slice(0, 4)
  }, [selectableCategories])

  const from = accountsById.get(form.accountId)
  const to = accountsById.get(form.toAccountId)
  const crossCurrency = form.type === 'Transfer' && from && to && from.currency !== to.currency

  function set(field: keyof TransactionFormState, value: string) {
    setForm((f) => ({ ...f, [field]: value }))
    setErrors((e) => ({ ...e, [field]: undefined }))
  }

  function setType(type: TransactionType) {
    setForm((f) => {
      const keepCategory = categories.find((c) => c.id === f.categoryId)?.type === (type === 'Income' ? 'Income' : 'Expense')
      return { ...f, type, categoryId: keepCategory ? f.categoryId : '' }
    })
    setErrors({})
  }

  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    const found = validateTransaction(form, accountsById)
    setErrors(found)
    setFormError(null)
    if (Object.keys(found).length) return

    setBusy(true)
    try {
      await onSubmit(toPayload(form, accountsById))
    } catch (err) {
      if (err instanceof ApiError && Object.keys(err.errors).length) setErrors(err.errors)
      else setFormError(err instanceof Error ? err.message : 'Щось пішло не так')
      setBusy(false)
    }
  }

  const fieldError = (name: string): string | undefined => {
    const value = errors[name]
    return Array.isArray(value) ? value[0] : value
  }
  const errorProps = (name: string) => ({
    'aria-invalid': fieldError(name) ? true : undefined,
    'aria-describedby': fieldError(name) ? `${id}-${name}-error` : undefined,
  })
  const errorText = (name: string) =>
    fieldError(name) ? <span id={`${id}-${name}-error`} className="field-error">{fieldError(name)}</span> : null

  return (
    <form id={id} className="form-grid" onSubmit={submit} noValidate aria-busy={busy}>
      <div className={styles.types} role="radiogroup" aria-label="Тип операції">
        {TYPES.map((t) => (
          <label key={t.value} className={`${styles.type} ${form.type === t.value ? styles[`active${t.value}`] : ''}`}>
            <input type="radio" name={`${id}-type`} value={t.value} checked={form.type === t.value}
              onChange={() => setType(t.value)} className="visually-hidden" />
            {t.label}
          </label>
        ))}
      </div>

      {formError && <div className={styles.alert} role="alert">{formError}</div>}

      <div className="field">
        <label htmlFor={`${id}-amount`}>Сума{from ? ` (${from.currency})` : ''}</label>
        <input id={`${id}-amount`} className={`input amount ${styles.amount}`} inputMode="decimal" autoComplete="off"
          placeholder="0,00" value={form.amount} onChange={(e) => set('amount', e.target.value)} data-autofocus {...errorProps('amount')} />
        {errorText('amount')}
      </div>

      <div className={form.type === 'Transfer' ? styles.twoCols : undefined}>
        <div className="field">
          <label htmlFor={`${id}-account`}>{form.type === 'Transfer' ? 'З рахунку' : 'Рахунок'}</label>
          <select id={`${id}-account`} className="select" value={form.accountId} onChange={(e) => set('accountId', e.target.value)} {...errorProps('accountId')}>
            <option value="" disabled>Оберіть рахунок</option>
            {selectableAccounts.map((a) => <option key={a.id} value={a.id}>{a.name} · {a.currency}</option>)}
          </select>
          {errorText('accountId')}
        </div>
        {form.type === 'Transfer' && (
          <div className="field">
            <label htmlFor={`${id}-to-account`}>На рахунок</label>
            <select id={`${id}-to-account`} className="select" value={form.toAccountId} onChange={(e) => set('toAccountId', e.target.value)} {...errorProps('toAccountId')}>
              <option value="" disabled>Оберіть рахунок</option>
              {selectableAccounts.map((a) => <option key={a.id} value={a.id}>{a.name} · {a.currency}</option>)}
            </select>
            {errorText('toAccountId')}
          </div>
        )}
      </div>

      {crossCurrency && (
        <div className="field">
          <label htmlFor={`${id}-to-amount`}>Сума зарахування ({to?.currency})</label>
          <input id={`${id}-to-amount`} className="input amount" inputMode="decimal" autoComplete="off" placeholder="0,00"
            value={form.toAmount} onChange={(e) => set('toAmount', e.target.value)} {...errorProps('toAmount')} />
          <span className="muted" style={{ fontSize: 'var(--font-size-xs)' }}>За фактичним курсом банку</span>
          {errorText('toAmount')}
        </div>
      )}

      {form.type !== 'Transfer' && (
        <div className="field">
          <label htmlFor={`${id}-category`}>Категорія</label>
          {recent.length > 0 && (
            <div className={styles.chips} aria-label="Останні категорії">
              {recent.map((c) => (
                <button key={c.id} type="button" className={`${styles.chip} ${form.categoryId === c.id ? styles.chipActive : ''}`}
                  onClick={() => set('categoryId', c.id)} aria-pressed={form.categoryId === c.id}>
                  <span aria-hidden="true">{c.icon}</span> {c.name}
                </button>
              ))}
            </div>
          )}
          <select id={`${id}-category`} className="select" value={form.categoryId} onChange={(e) => set('categoryId', e.target.value)} {...errorProps('categoryId')}>
            <option value="" disabled>Оберіть категорію</option>
            {selectableCategories.map((c) => <option key={c.id} value={c.id}>{c.icon} {c.name}</option>)}
          </select>
          {errorText('categoryId')}
        </div>
      )}

      <div className={styles.twoCols}>
        <div className="field">
          <label htmlFor={`${id}-date`}>Дата</label>
          <input id={`${id}-date`} type="date" className="input" value={form.date} onChange={(e) => set('date', e.target.value)} {...errorProps('date')} />
          {errorText('date')}
        </div>
        <div className="field">
          <label htmlFor={`${id}-description`}>Опис</label>
          <input id={`${id}-description`} className="input" maxLength={500} value={form.description}
            onChange={(e) => set('description', e.target.value)} placeholder="Необовʼязково" />
        </div>
      </div>
    </form>
  )
}
