import { useState } from 'react'
import type { Budget, BudgetsResponse } from '../../api/types'
import { api, errorMessage } from '../../api/client'
import { usePeriod } from '../../data/PeriodContext'
import { useReferenceData } from '../../data/ReferenceDataContext'
import { useAsync } from '../../hooks/useAsync'
import ConfirmDialog from '../../components/ui/ConfirmDialog'
import EmptyState from '../../components/ui/EmptyState'
import Icon from '../../components/ui/Icon'
import { SkeletonCard } from '../../components/ui/Skeleton'
import { useToast } from '../../components/ui/ToastContext'
import { formatMoney, formatMonth } from '../../utils/format'
import BudgetCard from './BudgetCard'
import BudgetFormModal from './BudgetFormModal'
import styles from './BudgetsPage.module.css'

export default function BudgetsPage() {
  const { month } = usePeriod()
  const { categories, version } = useReferenceData()
  const toast = useToast()
  const [form, setForm] = useState<{ budget: Budget | null } | null>(null)
  const [deleting, setDeleting] = useState<Budget | null>(null)
  const { data, error, reload } = useAsync(() => api.get<BudgetsResponse>(`/api/budgets?month=${month}`), [month, version])

  const used = new Set(data?.items.map((b) => b.categoryId))
  const available = categories.filter((c) => c.type === 'Expense' && !c.isArchived && !used.has(c.id))
  const totals = (data?.items ?? []).reduce((t, b) => ({ limit: t.limit + b.limit, spent: t.spent + b.spent }), { limit: 0, spent: 0 })

  async function remove(budget: Budget) {
    try {
      await api.delete(`/api/budgets/${budget.id}`)
      toast.success('Бюджет видалено')
      reload()
    } catch (err) {
      toast.error(errorMessage(err))
      throw err
    }
  }

  return (
    <section className="page">
      <div className="page-header">
        <div>
          <h1>Бюджети</h1>
          <p className="muted">{formatMonth(month)}{data && totals.limit > 0 && ` · витрачено ${formatMoney(totals.spent, data.currency)} з ${formatMoney(totals.limit, data.currency)}`}</p>
        </div>
        <button type="button" className="btn btn-primary" onClick={() => setForm({ budget: null })} disabled={available.length === 0}>
          <Icon name="plus" size={18} /> Новий бюджет
        </button>
      </div>

      {error && <div className="card expense" role="alert">{error.message}</div>}
      {!data && !error && <div className="grid-cards"><SkeletonCard /><SkeletonCard /><SkeletonCard /></div>}

      {data && data.items.length === 0 && (
        <EmptyState
          icon="budget"
          title="Бюджетів ще немає"
          text="Задайте місячний ліміт для категорії, наприклад «Продукти — 12 000 грн», і стежте за прогресом."
          action={<button type="button" className="btn btn-primary" onClick={() => setForm({ budget: null })}>Створити бюджет</button>}
        />
      )}

      {data && data.items.length > 0 && (
        <div className={styles.grid}>
          {data.items.map((b) => (
            <BudgetCard
              key={b.id}
              budget={b}
              currency={data.currency}
              actions={
                <span className={styles.actions}>
                  <button type="button" className="icon-btn" onClick={() => setForm({ budget: b })} aria-label={`Змінити ліміт «${b.categoryName}»`}>
                    <Icon name="edit" size={16} />
                  </button>
                  <button type="button" className="icon-btn" onClick={() => setDeleting(b)} aria-label={`Видалити бюджет «${b.categoryName}»`}>
                    <Icon name="trash" size={16} />
                  </button>
                </span>
              }
            />
          ))}
        </div>
      )}

      {form && (
        <BudgetFormModal
          budget={form.budget}
          categories={available}
          currency={data?.currency ?? 'UAH'}
          onSaved={() => {
            toast.success(form.budget ? 'Ліміт оновлено' : 'Бюджет створено')
            setForm(null)
            reload()
          }}
          onClose={() => setForm(null)}
        />
      )}
      {deleting && (
        <ConfirmDialog title="Видалити бюджет?" message={`Бюджет «${deleting.categoryName}» буде видалено. Операції не зміняться.`}
          onConfirm={() => remove(deleting)} onClose={() => setDeleting(null)} />
      )}
    </section>
  )
}
