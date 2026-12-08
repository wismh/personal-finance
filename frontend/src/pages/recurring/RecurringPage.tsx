import { useState } from 'react'
import { Link } from 'react-router'
import { api, errorMessage } from '../../api/client'
import type { RecurringTemplate } from '../../api/types'
import { useReferenceData } from '../../data/ReferenceDataContext'
import { useAsync } from '../../hooks/useAsync'
import ConfirmDialog from '../../components/ui/ConfirmDialog'
import EmptyState from '../../components/ui/EmptyState'
import Icon from '../../components/ui/Icon'
import { SkeletonRows } from '../../components/ui/Skeleton'
import { useToast } from '../../components/ui/ToastContext'
import { formatDate, formatMoney, plural } from '../../utils/format'
import RecurringFormModal from './RecurringFormModal'
import { frequencyLabel } from './frequencies'
import styles from './RecurringPage.module.css'

export default function RecurringPage() {
  const { activeAccounts, categories, version, notifyTransactionsChanged } = useReferenceData()
  const toast = useToast()
  const [editing, setEditing] = useState<'new' | RecurringTemplate | null>(null)
  const [deleting, setDeleting] = useState<RecurringTemplate | null>(null)
  const [running, setRunning] = useState(false)
  const { data, error, reload } = useAsync(() => api.get<RecurringTemplate[]>('/api/recurring'), [version])

  function saved(template: RecurringTemplate) {
    toast.success(editing === 'new' ? `Регулярний платіж створено. Наступний: ${formatDate(template.nextRunDate)}` : 'Збережено')
    setEditing(null)
    reload()
    notifyTransactionsChanged()
  }

  async function runNow() {
    setRunning(true)
    try {
      const { created } = await api.post<{ created: number }>('/api/recurring/run')
      toast.success(created ? `Створено ${created} ${plural(created, ['операцію', 'операції', 'операцій'])}` : 'Немає платежів, що мали відбутися')
      if (created) notifyTransactionsChanged()
      reload()
    } catch (err) {
      toast.error(errorMessage(err))
    } finally {
      setRunning(false)
    }
  }

  async function remove(template: RecurringTemplate) {
    try {
      await api.delete(`/api/recurring/${template.id}`)
      toast.success('Регулярний платіж видалено. Уже створені операції залишилися.')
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
          <h1>Регулярні платежі</h1>
          <p className="muted">Операції створюються автоматично в день платежу.</p>
        </div>
        <div className="row">
          <button type="button" className="btn" onClick={runNow} disabled={running || !data?.length}>
            <Icon name="repeat" size={16} /> Запустити зараз
          </button>
          <button type="button" className="btn btn-primary" onClick={() => setEditing('new')} disabled={activeAccounts.length === 0}>
            <Icon name="plus" size={16} /> Додати
          </button>
        </div>
      </div>

      {error && <p role="alert" className="expense">{error.message}</p>}

      {!data ? <div className="card"><SkeletonRows rows={3} /></div> : data.length === 0 ? (
        <EmptyState icon="repeat" title="Регулярних платежів немає"
          text={activeAccounts.length === 0 ? 'Спершу створіть рахунок.' : 'Додайте оренду, підписки чи зарплату, і вони записуватимуться самі.'}
          action={activeAccounts.length === 0
            ? <Link to="/accounts?new=1" className="btn btn-primary">Створити рахунок</Link>
            : <button type="button" className="btn btn-primary" onClick={() => setEditing('new')}>Додати платіж</button>} />
      ) : (
        <ul className={styles.list}>
          {data.map((t) => (
            <li key={t.id} className={`card ${styles.item} ${t.isActive ? '' : styles.paused}`}>
              <span className={styles.icon} aria-hidden="true">{t.categoryIcon}</span>
              <div className={styles.main}>
                <h2 className={styles.title}>{t.description || t.categoryName}</h2>
                <p className="muted">
                  {frequencyLabel(t.frequency)} · {t.categoryName} · {t.accountName}
                </p>
              </div>
              <div className={styles.meta}>
                <span className={`amount ${t.type === 'Income' ? 'income' : 'expense'} ${styles.amount}`}>
                  {formatMoney(t.type === 'Income' ? t.amount : -t.amount, t.currency, { sign: t.type === 'Income' })}
                </span>
                {t.isActive
                  ? <span className="muted">наступний {formatDate(t.nextRunDate)}</span>
                  : <span className="badge">призупинено</span>}
              </div>
              <div className={styles.actions}>
                <button type="button" className="icon-btn" onClick={() => setEditing(t)} aria-label={`Редагувати ${t.description || t.categoryName}`}>
                  <Icon name="edit" size={16} />
                </button>
                <button type="button" className="icon-btn" onClick={() => setDeleting(t)} aria-label={`Видалити ${t.description || t.categoryName}`}>
                  <Icon name="trash" size={16} />
                </button>
              </div>
            </li>
          ))}
        </ul>
      )}

      {editing && (
        <RecurringFormModal template={editing === 'new' ? null : editing} accounts={activeAccounts} categories={categories}
          onSaved={saved} onClose={() => setEditing(null)} />
      )}
      {deleting && (
        <ConfirmDialog title="Видалити регулярний платіж?" message="Нові операції більше не створюватимуться. Уже створені залишаться в історії."
          onConfirm={() => remove(deleting)} onClose={() => setDeleting(null)} />
      )}
    </section>
  )
}
