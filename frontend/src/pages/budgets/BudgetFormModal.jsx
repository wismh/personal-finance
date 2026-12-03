import { useState } from 'react'
import { api } from '../../api/client.js'
import Modal from '../../components/ui/Modal.jsx'
import { parseAmount } from '../../utils/format.js'

export default function BudgetFormModal({ budget, categories, currency, onSaved, onClose }) {
  const [categoryId, setCategoryId] = useState(budget?.categoryId ?? categories[0]?.id ?? '')
  const [amount, setAmount] = useState(budget ? String(budget.limit).replace('.', ',') : '')
  const [errors, setErrors] = useState({})
  const [busy, setBusy] = useState(false)

  async function submit(e) {
    e.preventDefault()
    const value = parseAmount(amount)
    const found = {}
    if (!budget && !categoryId) found.categoryId = 'Оберіть категорію'
    if (Number.isNaN(value) || value <= 0) found.amount = 'Ліміт має бути більшим за нуль'
    setErrors(found)
    if (Object.keys(found).length) return
    setBusy(true)
    try {
      if (budget) await api.put(`/api/budgets/${budget.id}`, { amount: value })
      else await api.post('/api/budgets', { categoryId, amount: value })
      onSaved()
    } catch (err) {
      setErrors({ amount: err.fieldError?.('amount') ?? err.fieldError?.('categoryId') ?? err.message })
      setBusy(false)
    }
  }

  return (
    <Modal
      title={budget ? `Бюджет «${budget.categoryName}»` : 'Новий бюджет'}
      onClose={onClose}
      size="sm"
      footer={
        <>
          <button type="button" className="btn" onClick={onClose}>Скасувати</button>
          <button type="submit" form="budget-form" className="btn btn-primary" disabled={busy}>Зберегти</button>
        </>
      }
    >
      <form id="budget-form" className="form-grid" onSubmit={submit} noValidate>
        {!budget && (
          <div className="field">
            <label htmlFor="budget-category">Категорія витрат</label>
            <select id="budget-category" className="select" value={categoryId} onChange={(e) => setCategoryId(e.target.value)}
              aria-invalid={errors.categoryId ? true : undefined}>
              {categories.length === 0 && <option value="">Усі категорії вже мають бюджет</option>}
              {categories.map((c) => <option key={c.id} value={c.id}>{c.icon} {c.name}</option>)}
            </select>
            {errors.categoryId && <span className="field-error">{errors.categoryId}</span>}
          </div>
        )}
        <div className="field">
          <label htmlFor="budget-amount">Ліміт на місяць ({currency})</label>
          <input id="budget-amount" className="input amount" inputMode="decimal" value={amount} onChange={(e) => setAmount(e.target.value)}
            data-autofocus aria-invalid={errors.amount ? true : undefined} aria-describedby="budget-amount-error" placeholder="12 000" />
          {errors.amount && <span id="budget-amount-error" className="field-error">{errors.amount}</span>}
        </div>
      </form>
    </Modal>
  )
}
