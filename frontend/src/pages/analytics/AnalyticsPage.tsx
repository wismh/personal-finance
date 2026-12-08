import { useState } from 'react'
import { Link } from 'react-router'
import { api, toQuery } from '../../api/client'
import type {
  AnalyticsSummary,
  CategoryBreakdown as CategoryBreakdownRow,
  CategoryType,
  Timeseries,
  TopExpense,
} from '../../api/types'
import { usePeriod } from '../../data/PeriodContext'
import { useReferenceData } from '../../data/ReferenceDataContext'
import { useAsync } from '../../hooks/useAsync'
import DonutChart from '../../components/charts/DonutChart'
import TrendChart from '../../components/charts/TrendChart'
import EmptyState from '../../components/ui/EmptyState'
import { Skeleton, SkeletonCard } from '../../components/ui/Skeleton'
import { formatDate, formatMoney, formatPercent, plural } from '../../utils/format'
import { PERIODS, resolvePeriod, toChartPoints, type PeriodKey } from './analyticsPeriods'
import styles from './AnalyticsPage.module.css'

export default function AnalyticsPage() {
  const { month } = usePeriod()
  const { version } = useReferenceData()
  const [period, setPeriod] = useState<PeriodKey>('month')
  const [categoryType, setCategoryType] = useState<CategoryType>('Expense')
  const [variant, setVariant] = useState<'bar' | 'line'>('bar')
  const { from, to, granularity } = resolvePeriod(period, month)
  const range = toQuery({ from, to })

  const summary = useAsync(() => api.get<AnalyticsSummary>(`/api/analytics/summary${range}`), [range, version])
  const categories = useAsync(
    () => api.get<CategoryBreakdownRow[]>(`/api/analytics/categories${range}&type=${categoryType}`),
    [range, categoryType, version],
  )
  const series = useAsync(
    () => api.get<Timeseries>(`/api/analytics/timeseries${range}&granularity=${granularity}`),
    [range, granularity, version],
  )
  const top = useAsync(() => api.get<TopExpense[]>(`/api/analytics/top-expenses${range}&limit=5`), [range, version])

  const s = summary.data
  const currency = s?.baseCurrency ?? 'UAH'
  const error = summary.error ?? categories.error ?? series.error ?? top.error

  return (
    <section className="page">
      <div className="page-header">
        <div>
          <h1>Аналітика</h1>
          <p className="muted">{formatDate(from)} – {formatDate(to)}</p>
        </div>
        <div className={styles.segmented} role="group" aria-label="Період">
          {PERIODS.map((p) => (
            <button key={p.value} type="button" className={`btn btn-sm ${period === p.value ? 'btn-primary' : ''}`}
              aria-pressed={period === p.value} onClick={() => setPeriod(p.value)}>{p.label}</button>
          ))}
        </div>
      </div>

      {error && <p role="alert" className="expense">{error.message}</p>}

      <div className={styles.stats}>
        {!s ? [1, 2, 3, 4].map((i) => <SkeletonCard key={i} />) : (
          <>
            <Stat label="Доходи" value={formatMoney(s.income, currency)} tone="income" />
            <Stat label="Витрати" value={formatMoney(s.expense, currency)} tone="expense" />
            <Stat label="Грошовий потік" value={formatMoney(s.net, currency, { sign: true })} tone={s.net >= 0 ? 'income' : 'expense'} />
            <Stat label="Баланс усіх рахунків" value={formatMoney(s.totalBalance, currency)}
              hint={s.missingRates ? 'деяких курсів бракує' : `${s.transactionCount} ${plural(s.transactionCount, ['операція', 'операції', 'операцій'])} за період`} />
          </>
        )}
      </div>

      {s && s.transactionCount === 0 ? (
        <EmptyState title="За цей період операцій немає" text="Оберіть інший місяць угорі або довший період."
          action={<Link to="/transactions" className="btn">До операцій</Link>} />
      ) : (
        <>
          <section className="card" aria-labelledby="trend-title">
            <div className={styles.sectionHead}>
              <h2 id="trend-title">Доходи та витрати {granularity === 'Day' ? 'по днях' : 'по місяцях'}</h2>
              <div className={styles.segmented} role="group" aria-label="Вигляд графіка">
                <button type="button" className={`btn btn-sm ${variant === 'bar' ? 'btn-primary' : ''}`} aria-pressed={variant === 'bar'} onClick={() => setVariant('bar')}>Стовпці</button>
                <button type="button" className={`btn btn-sm ${variant === 'line' ? 'btn-primary' : ''}`} aria-pressed={variant === 'line'} onClick={() => setVariant('line')}>Лінії</button>
              </div>
            </div>
            {!series.data ? <Skeleton height={240} /> : (
              <TrendChart points={toChartPoints(series.data.points, granularity)} currency={currency} variant={variant} title="Доходи та витрати" />
            )}
          </section>

          <div className={styles.columns}>
            <section className="card" aria-labelledby="categories-title">
              <div className={styles.sectionHead}>
                <h2 id="categories-title">Структура {categoryType === 'Expense' ? 'витрат' : 'доходів'}</h2>
                <div className={styles.segmented} role="group" aria-label="Тип">
                  <button type="button" className={`btn btn-sm ${categoryType === 'Expense' ? 'btn-primary' : ''}`} aria-pressed={categoryType === 'Expense'} onClick={() => setCategoryType('Expense')}>Витрати</button>
                  <button type="button" className={`btn btn-sm ${categoryType === 'Income' ? 'btn-primary' : ''}`} aria-pressed={categoryType === 'Income'} onClick={() => setCategoryType('Income')}>Доходи</button>
                </div>
              </div>
              <CategoryBreakdown rows={categories.data} currency={currency} type={categoryType} />
            </section>

            <section className="card" aria-labelledby="top-title">
              <h2 id="top-title" className={styles.sectionTitle}>Найбільші витрати</h2>
              {!top.data ? <Skeleton height={200} /> : top.data.length === 0 ? <p className="muted">Витрат немає.</p> : (
                <ol className={styles.top}>
                  {top.data.map((t) => (
                    <li key={t.id}>
                      <span className={styles.topIcon} aria-hidden="true">{t.categoryIcon}</span>
                      <span className={styles.topText}>
                        <span className={styles.topTitle}>{t.description || t.categoryName}</span>
                        <span className="muted">{formatDate(t.date)} · {t.categoryName} · {t.accountName}</span>
                      </span>
                      <span className={`amount expense ${styles.topAmount}`}>
                        {formatMoney(t.amount, t.currency)}
                        {t.currency !== currency && t.amountInBase != null && <span className="muted">≈ {formatMoney(t.amountInBase, currency)}</span>}
                      </span>
                    </li>
                  ))}
                </ol>
              )}
            </section>
          </div>
        </>
      )}
    </section>
  )
}

interface StatProps {
  label: string
  value: string
  tone?: 'income' | 'expense'
  hint?: string
}

function Stat({ label, value, tone, hint }: StatProps) {
  return (
    <article className={`card ${styles.stat}`}>
      <h2 className={styles.statLabel}>{label}</h2>
      <p className={`amount ${styles.statValue} ${tone ?? ''}`}>{value}</p>
      {hint && <p className="muted">{hint}</p>}
    </article>
  )
}

interface CategoryBreakdownProps {
  rows: CategoryBreakdownRow[] | undefined
  currency: string
  type: CategoryType
}

function CategoryBreakdown({ rows, currency, type }: CategoryBreakdownProps) {
  if (!rows) return <Skeleton height={200} />
  if (rows.length === 0) return <p className="muted">{type === 'Expense' ? 'Витрат' : 'Доходів'} за період немає.</p>
  const total = rows.reduce((sum, r) => sum + r.amount, 0)
  return (
    <div className={styles.breakdown}>
      <DonutChart
        items={rows.map((r) => ({ id: r.categoryId, label: r.name, value: r.amount, color: r.color }))}
        centerLabel="Разом"
        centerValue={formatMoney(total, currency)}
        label={`Структура ${type === 'Expense' ? 'витрат' : 'доходів'}: ${rows.slice(0, 3).map((r) => `${r.name} ${formatPercent(r.percent, 1)}`).join(', ')}`}
      />
      <div className="table-wrap">
        <table className="table">
          <thead>
            <tr><th scope="col">Категорія</th><th scope="col" className="num">Сума</th><th scope="col" className="num">Частка</th></tr>
          </thead>
          <tbody>
            {rows.map((r) => (
              <tr key={r.categoryId}>
                <td><span className={styles.catName}><span className="dot" style={{ background: r.color }} aria-hidden="true" />{r.icon} {r.name}</span></td>
                <td className="num">{formatMoney(r.amount, currency)}</td>
                <td className="num">{formatPercent(r.percent, 1)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  )
}
