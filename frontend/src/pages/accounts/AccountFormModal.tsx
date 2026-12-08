import { useState, type ChangeEvent, type FormEvent } from 'react'
import { api, errorMessage, validationErrors } from '../../api/client'
import type { Account, AccountType, SaveAccountRequest } from '../../api/types'
import Modal from '../../components/ui/Modal'
import { ACCOUNT_CURRENCIES } from '../../utils/currencies'
import { parseAmount } from '../../utils/format'
import { ACCOUNT_TYPES } from '../../utils/labels'

interface AccountFormModalProps {
  account?: Account | null
  defaultCurrency?: string
  onSaved: (account: Account) => void
  onClose: () => void
}

export default function AccountFormModal({ account, defaultCurrency = 'UAH', onSaved, onClose }: AccountFormModalProps) {
  const [form, setForm] = useState<{ name: string; type: AccountType; currency: string; initialBalance: string }>({
    name: account?.name ?? '',
    type: account?.type ?? 'DebitCard',
    currency: account?.currency ?? defaultCurrency,
    initialBalance: account ? String(account.initialBalance).replace('.', ',') : '0',
  })
  const [errors, setErrors] = useState<Record<string, string[]>>({})
  const [busy, setBusy] = useState(false)
  const currencyLocked = Boolean(account?.hasTransactions)

  const set = (field: keyof typeof form) => (e: ChangeEvent<HTMLInputElement | HTMLSelectElement>) => setForm((f) => ({ ...f, [field]: e.target.value }))

  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    const initialBalance = parseAmount(form.initialBalance || '0')
    const found: Record<string, string[]> = {}
    if (!form.name.trim()) found.name = ['Вкажіть назву рахунку']
    if (Number.isNaN(initialBalance)) found.initialBalance = ['Некоректна сума']
    setErrors(found)
    if (Object.keys(found).length) return

    setBusy(true)
    const payload: SaveAccountRequest = { name: form.name.trim(), type: form.type, currency: form.currency, initialBalance }
    try {
      const saved = account
        ? await api.put<Account>(`/api/accounts/${account.id}`, { ...payload, isArchived: account.isArchived })
        : await api.post<Account>('/api/accounts', payload)
      onSaved(saved)
    } catch (err) {
      const fields = validationErrors(err)
      setErrors(Object.keys(fields).length ? fields : { name: [errorMessage(err)] })
      setBusy(false)
    }
  }

  return (
    <Modal
      title={account ? 'Редагувати рахунок' : 'Новий рахунок'}
      onClose={onClose}
      size="sm"
      footer={
        <>
          <button type="button" className="btn" onClick={onClose}>Скасувати</button>
          <button type="submit" form="account-form" className="btn btn-primary" disabled={busy}>Зберегти</button>
        </>
      }
    >
      <form id="account-form" className="form-grid" onSubmit={submit} noValidate>
        <div className="field">
          <label htmlFor="acc-name">Назва</label>
          <input id="acc-name" className="input" value={form.name} onChange={set('name')} maxLength={100} data-autofocus
            aria-invalid={errors.name ? true : undefined} aria-describedby="acc-name-error" placeholder="Наприклад, Monobank" />
          {errors.name && <span id="acc-name-error" className="field-error">{errors.name[0]}</span>}
        </div>
        <div className="field">
          <label htmlFor="acc-type">Тип</label>
          <select id="acc-type" className="select" value={form.type} onChange={set('type')}>
            {ACCOUNT_TYPES.map((t) => <option key={t.value} value={t.value}>{t.label}</option>)}
          </select>
        </div>
        <div className="field">
          <label htmlFor="acc-currency">Валюта</label>
          <select id="acc-currency" className="select" value={form.currency} onChange={set('currency')} disabled={currencyLocked}
            aria-describedby="acc-currency-help">
            {ACCOUNT_CURRENCIES.map((c) => <option key={c} value={c}>{c}</option>)}
          </select>
          {currencyLocked && <span id="acc-currency-help" className="muted" style={{ fontSize: 'var(--font-size-xs)' }}>Валюту не можна змінити після першої операції</span>}
          {errors.currency && <span className="field-error">{errors.currency[0]}</span>}
        </div>
        <div className="field">
          <label htmlFor="acc-initial">Початковий баланс</label>
          <input id="acc-initial" className="input amount" inputMode="decimal" value={form.initialBalance} onChange={set('initialBalance')}
            aria-invalid={errors.initialBalance ? true : undefined} />
          {errors.initialBalance && <span className="field-error">{errors.initialBalance[0]}</span>}
        </div>
      </form>
    </Modal>
  )
}
