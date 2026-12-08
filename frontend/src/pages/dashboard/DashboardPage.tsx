import { useState } from 'react'
import { Link } from 'react-router'
import { api } from '../../api/client'
import type { BudgetsResponse, Dashboard, PagedResult, Transaction } from '../../api/types'
import { usePeriod } from '../../data/PeriodContext'
import { useReferenceData } from '../../data/ReferenceDataContext'
import { useAsync } from '../../hooks/useAsync'
import EmptyState from '../../components/ui/EmptyState'
import { Skeleton, SkeletonCard } from '../../components/ui/Skeleton'
import QuickAddModal from '../../components/transactions/QuickAddModal'
import TransactionList from '../../components/transactions/TransactionList'
import BudgetCard from '../budgets/BudgetCard'
import { monthRange } from '../../utils/dates'
import { formatDate, formatMoney, formatMonth } from '../../utils/format'
import DashboardTrend from './DashboardTrend'
import styles from './DashboardPage.module.css'

export default function DashboardPage() {
  const { month } = usePeriod()
  const { accounts, loaded, version } = useReferenceData()
  const [editing, setEditing] = useState<Transaction | null>(null)
  const { from, to } = monthRange(month)

  const summary = useAsync(() => api.get<Dashboard>(`/api/dashboard?month=${month}`), [month, version])
  const budgets = useAsync(() => api.get<BudgetsResponse>(`/api/budgets?month=${month}`), [month, version])
  const recent = useAsync(() => api.get<PagedResult<Transaction>>(`/api/transactions?pageSize=7&from=${from}&to=${to}`), [month, version])

  if (loaded && accounts.length === 0) {
    return (
      <section className="page">
        <h1>Огляд</h1>
        <EmptyState
          title="Створіть перший рахунок, щоб почати облік"
          text="Додайте картку чи готівку, і тут зʼявиться загальний баланс, витрати за місяць і стан бюджетів."
          action={<Link to="/accounts?new=1" className="btn btn-primary">Створити рахунок</Link>}
        />
      </section>
    )
  }

  const d = summary.data
  const topBudgets = [...(budgets.data?.items ?? [])].sort((a, b) => b.percent - a.percent).slice(0, 4)

  return (
    <section className="page">
      <div className="page-header">
        <h1>Огляд</h1>
        <span className="muted">{formatMonth(month)}</span>
      </div>

      <div className={styles.stats}>
        {!d ? (
          <>
            <SkeletonCard /><SkeletonCard /><SkeletonCard /><SkeletonCard />
          </>
        ) : (
          <>
            <article className={`card ${styles.stat} ${styles.total}`}>
              <h2 className={styles.statLabel}>Загальний баланс</h2>
              <p className={`amount ${styles.statValue}`}>{formatMoney(d.totalBalance, d.baseCurrency)}</p>
              <p className={styles.hint}>
                за курсом НБУ на {formatDate(d.ratesDate)}
                {d.missingRates && <span className="warning"> · деяких курсів бракує</span>}
              </p>
            </article>
            <article className={`card ${styles.stat}`}>
              <h2 className={styles.statLabel}>Доходи</h2>
              <p className={`amount income ${styles.statValue}`}>{formatMoney(d.income, d.baseCurrency)}</p>
            </article>
            <article className={`card ${styles.stat}`}>
              <h2 className={styles.statLabel}>Витрати</h2>
              <p className={`amount expense ${styles.statValue}`}>{formatMoney(d.expense, d.baseCurrency)}</p>
            </article>
            <article className={`card ${styles.stat}`}>
              <h2 className={styles.statLabel}>Грошовий потік</h2>
              <p className={`amount ${styles.statValue} ${d.net >= 0 ? 'income' : 'expense'}`}>{formatMoney(d.net, d.baseCurrency, { sign: true })}</p>
            </article>
          </>
        )}
      </div>

      <div className={styles.columns}>
        <div className={styles.column}>
          <DashboardTrend month={month} version={version} currency={d?.baseCurrency} />

          <section className="card" aria-labelledby="recent-title">
            <div className={styles.sectionHead}>
              <h2 id="recent-title">Останні операції</h2>
              <Link to={`/transactions?from=${from}&to=${to}`}>Усі</Link>
            </div>
            {!recent.data ? (
              <div className={styles.skeletonList}>{[1, 2, 3, 4].map((i) => <Skeleton key={i} height={40} />)}</div>
            ) : recent.data.items.length === 0 ? (
              <p className="muted">За цей місяць операцій немає.</p>
            ) : (
              <TransactionList items={recent.data.items} onSelect={setEditing} />
            )}
          </section>
        </div>

        <div className={styles.column}>
          <section className="card" aria-labelledby="accounts-title">
            <div className={styles.sectionHead}>
              <h2 id="accounts-title">Рахунки</h2>
              <Link to="/accounts">Керувати</Link>
            </div>
            {!d ? <Skeleton height={80} /> : (
              <ul className={styles.accounts}>
                {d.accounts.filter((a) => !a.isArchived).map((a) => (
                  <li key={a.id}>
                    <span>{a.name}</span>
                    <span className="amount">
                      <span className={a.balance < 0 ? 'expense' : ''}>{formatMoney(a.balance, a.currency)}</span>
                      {a.currency !== d.baseCurrency && a.balanceInBase != null && (
                        <span className={styles.converted}>≈ {formatMoney(a.balanceInBase, d.baseCurrency)}</span>
                      )}
                    </span>
                  </li>
                ))}
              </ul>
            )}
          </section>

          <section className="card" aria-labelledby="budgets-title">
            <div className={styles.sectionHead}>
              <h2 id="budgets-title">Бюджети</h2>
              <Link to="/budgets">Усі</Link>
            </div>
            {!budgets.data ? (
              <Skeleton height={80} />
            ) : topBudgets.length === 0 ? (
              <p className="muted">Бюджетів немає. <Link to="/budgets">Створити</Link></p>
            ) : (
              <div className={styles.budgets}>
                {topBudgets.map((b) => <BudgetCard key={b.id} budget={b} currency={budgets.data!.currency} compact />)}
              </div>
            )}
          </section>
        </div>
      </div>

      {editing && <QuickAddModal transaction={editing} onClose={() => setEditing(null)} />}
    </section>
  )
}
