import { useState, type ChangeEvent, type FormEvent } from 'react'
import { ApiError, api, errorMessage } from '../../api/client'
import type { Account, Category, RecurrenceFrequency, RecurringTemplate, TransactionType } from '../../api/types'
import Modal from '../../components/ui/Modal'
import { todayIso } from '../../utils/dates'
import { parseAmount } from '../../utils/format'
import { FREQUENCIES } from './frequencies'

/** Create or edit a recurring template. Type, frequency and start date are fixed once created. */
interface RecurringFormModalProps {
  template: RecurringTemplate | null
  accounts: Account[]
  categories: Category[]
  onSaved: (template: RecurringTemplate) => void
  onClose: () => void
}

interface RecurringForm {
  type: TransactionType
  accountId: string
  categoryId: string
  amount: string
  frequency: RecurrenceFrequency
  startDate: string
  description: string
  isActive: boolean
}

type FormErrors = Partial<Record<'accountId' | 'categoryId' | 'amount' | 'startDate' | 'form', string>>

export default function RecurringFormModal({ template, accounts, categories, onSaved, onClose }: RecurringFormModalProps) {
  const editing = Boolean(template)
  const [form, setForm] = useState<RecurringForm>(() => ({
    type: template?.type ?? 'Expense',
    accountId: template?.accountId ?? accounts[0]?.id ?? '',
    categoryId: template?.categoryId ?? '',
    amount: template ? String(template.amount).replace('.', ',') : '',
    frequency: template?.frequency ?? 'Monthly',
    startDate: template?.startDate ?? todayIso(),
    description: template?.description ?? '',
    isActive: template?.isActive ?? true,
  }))
  const [errors, setErrors] = useState<FormErrors>({})
  const [busy, setBusy] = useState(false)

  const categoryType = form.type === 'Income' ? 'Income' : 'Expense'
  const options = categories.filter((c) => c.type === categoryType && (!c.isArchived || c.id === template?.categoryId))
  const categoryId = options.some((c) => c.id === form.categoryId) ? form.categoryId : options[0]?.id ?? ''
  const set =
    (field: keyof RecurringForm) => (e: ChangeEvent<HTMLInputElement | HTMLSelectElement>) => {
      const target = e.target
      const value = target instanceof HTMLInputElement && target.type === 'checkbox' ? target.checked : target.value
      setForm((f) => ({ ...f, [field]: value }))
    }

  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    const amount = parseAmount(form.amount)
    const found: FormErrors = {}
    if (!form.accountId) found.accountId = 'Оберіть рахунок'
    if (!categoryId) found.categoryId = 'Оберіть категорію'
    if (Number.isNaN(amount) || amount <= 0) found.amount = 'Сума має бути більшою за нуль'
    if (!editing && !form.startDate) found.startDate = 'Вкажіть дату першого платежу'
    setErrors(found)
    if (Object.keys(found).length) return

    setBusy(true)
    const description = form.description.trim() || null
    try {
      const saved = template
        ? await api.put<RecurringTemplate>(`/api/recurring/${template.id}`, { accountId: form.accountId, categoryId, amount, description, isActive: form.isActive })
        : await api.post<RecurringTemplate>('/api/recurring', { type: form.type, accountId: form.accountId, categoryId, amount, description, frequency: form.frequency, startDate: form.startDate })
      onSaved(saved)
    } catch (err) {
      const field = (name: string) => (err instanceof ApiError ? err.fieldError(name) : undefined)
      const accountId = field('accountId')
      const categoryId = field('categoryId')
      const amount = field('amount')
      setErrors({
        accountId,
        categoryId,
        amount,
        form: accountId || categoryId || amount ? undefined : errorMessage(err),
      })
      setBusy(false)
    }
  }

  const fieldError = (name: keyof FormErrors) => errors[name] && <span id={`rec-${name}-error`} className="field-error">{errors[name]}</span>
  const invalid = (name: keyof FormErrors) =>
    errors[name] ? { 'aria-invalid': true, 'aria-describedby': `rec-${name}-error` } : {}

  return (
    <Modal
      title={editing ? 'Регулярний платіж' : 'Новий регулярний платіж'}
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn" onClick={onClose}>Скасувати</button>
          <button type="submit" form="recurring-form" className="btn btn-primary" disabled={busy}>Зберегти</button>
        </>
      }
    >
      <form id="recurring-form" className="form-grid" onSubmit={submit} noValidate>
        {errors.form && <p role="alert" className="field-error">{errors.form}</p>}
        {!editing && (
          <fieldset className="field" style={{ border: 0, padding: 0, margin: 0 }}>
            <legend className="field-label">Тип</legend>
            <div className="row">
              {[{ value: 'Expense', label: 'Витрата' }, { value: 'Income', label: 'Дохід' }].map((t) => (
                <label key={t.value} className="row" style={{ gap: 6 }}>
                  <input type="radio" name="rec-type" value={t.value} checked={form.type === t.value} onChange={set('type')} />
                  {t.label}
                </label>
              ))}
            </div>
          </fieldset>
        )}
        <div className="field">
          <label htmlFor="rec-amount">Сума</label>
          <input id="rec-amount" className="input amount" inputMode="decimal" value={form.amount} onChange={set('amount')} data-autofocus
            placeholder="199,00" {...invalid('amount')} />
          {fieldError('amount')}
        </div>
        <div className="field">
          <label htmlFor="rec-account">Рахунок</label>
          <select id="rec-account" className="select" value={form.accountId} onChange={set('accountId')} {...invalid('accountId')}>
            {accounts.map((a) => <option key={a.id} value={a.id}>{a.name} ({a.currency})</option>)}
          </select>
          {fieldError('accountId')}
        </div>
        <div className="field">
          <label htmlFor="rec-category">Категорія</label>
          <select id="rec-category" className="select" value={categoryId} onChange={set('categoryId')} {...invalid('categoryId')}>
            {options.map((c) => <option key={c.id} value={c.id}>{c.icon} {c.name}</option>)}
          </select>
          {fieldError('categoryId')}
        </div>
        {!editing && (
          <div className="row" style={{ alignItems: 'flex-start', flexWrap: 'wrap' }}>
            <div className="field" style={{ flex: '1 1 160px' }}>
              <label htmlFor="rec-frequency">Періодичність</label>
              <select id="rec-frequency" className="select" value={form.frequency} onChange={set('frequency')}>
                {FREQUENCIES.map((f) => <option key={f.value} value={f.value}>{f.label}</option>)}
              </select>
            </div>
            <div className="field" style={{ flex: '1 1 160px' }}>
              <label htmlFor="rec-start">Перший платіж</label>
              <input id="rec-start" type="date" className="input" value={form.startDate} onChange={set('startDate')} {...invalid('startDate')} />
              {fieldError('startDate')}
            </div>
          </div>
        )}
        {!editing && form.frequency === 'Monthly' && Number(form.startDate.slice(8, 10)) > 28 && (
          <p className="muted">У коротших місяцях платіж буде в останній день місяця.</p>
        )}
        <div className="field">
          <label htmlFor="rec-description">Опис</label>
          <input id="rec-description" className="input" value={form.description} onChange={set('description')} maxLength={500} placeholder="Netflix, оренда…" />
        </div>
        {editing && (
          <label className="row" style={{ gap: 8 }}>
            <input type="checkbox" checked={form.isActive} onChange={set('isActive')} />
            Активний (вимкніть, щоб призупинити)
          </label>
        )}
      </form>
    </Modal>
  )
}
