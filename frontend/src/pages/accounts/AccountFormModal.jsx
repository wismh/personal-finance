import { useState } from 'react'
import { api } from '../../api/client.js'
import Modal from '../../components/ui/Modal.jsx'
import { ACCOUNT_CURRENCIES } from '../../utils/currencies.js'
import { parseAmount } from '../../utils/format.js'
import { ACCOUNT_TYPES } from '../../utils/labels.js'

export default function AccountFormModal({ account, defaultCurrency = 'UAH', onSaved, onClose }) {
  const [form, setForm] = useState({
    name: account?.name ?? '',
    type: account?.type ?? 'DebitCard',
    currency: account?.currency ?? defaultCurrency,
    initialBalance: account ? String(account.initialBalance).replace('.', ',') : '0',
  })
  const [errors, setErrors] = useState({})
  const [busy, setBusy] = useState(false)
  const currencyLocked = Boolean(account?.hasTransactions)

  const set = (field) => (e) => setForm((f) => ({ ...f, [field]: e.target.value }))

  async function submit(e) {
    e.preventDefault()
    const initialBalance = parseAmount(form.initialBalance || '0')
    const found = {}
    if (!form.name.trim()) found.name = ['Вкажіть назву рахунку']
    if (Number.isNaN(initialBalance)) found.initialBalance = ['Некоректна сума']
    setErrors(found)
    if (Object.keys(found).length) return

    setBusy(true)
    const payload = { name: form.name.trim(), type: form.type, currency: form.currency, initialBalance }
    try {
      const saved = account
        ? await api.put(`/api/accounts/${account.id}`, { ...payload, isArchived: account.isArchived })
        : await api.post('/api/accounts', payload)
      onSaved(saved)
    } catch (err) {
      setErrors(Object.keys(err.errors ?? {}).length ? err.errors : { name: [err.message] })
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
