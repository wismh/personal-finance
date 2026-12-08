import type { ReactNode } from 'react'
import type { Budget, BudgetStatus } from '../../api/types'
import ProgressBar from '../../components/ui/ProgressBar'
import { formatMoney, formatPercent } from '../../utils/format'
import styles from './BudgetsPage.module.css'

const statusText: Record<BudgetStatus, string | null> = { Ok: null, Warning: 'Наближається до ліміту', Exceeded: 'Ліміт перевищено' }

interface BudgetCardProps {
  budget: Budget
  currency: string
  actions?: ReactNode
  compact?: boolean
}

export default function BudgetCard({ budget, currency, actions, compact = false }: BudgetCardProps) {
  const over = budget.remaining < 0
  return (
    <article className={`${compact ? '' : 'card'} ${styles.budget}`}>
      <header className={styles.head}>
        <span className={styles.icon} style={{ background: `${budget.categoryColor}22`, color: budget.categoryColor }} aria-hidden="true">
          {budget.categoryIcon || budget.categoryName[0]}
        </span>
        <h3 className={styles.name}>{budget.categoryName}</h3>
        <span className={`amount ${styles.percent} ${budget.status === 'Ok' ? '' : budget.status === 'Warning' ? 'warning' : 'expense'}`}>
          {formatPercent(budget.percent)}
        </span>
        {actions}
      </header>
      <ProgressBar percent={budget.percent} status={budget.status} label={`Бюджет «${budget.categoryName}»`} />
      <p className={styles.numbers}>
        <span className="amount">{formatMoney(budget.spent, currency)} <span className="muted">з {formatMoney(budget.limit, currency)}</span></span>
        <span className={`amount ${over ? 'expense' : 'muted'}`}>
          {over ? `понад ліміт ${formatMoney(-budget.remaining, currency)}` : `лишилось ${formatMoney(budget.remaining, currency)}`}
        </span>
      </p>
      {statusText[budget.status] && !compact && (
        <p className={`badge ${budget.status === 'Warning' ? 'badge-warning' : 'badge-expense'}`} role="status">{statusText[budget.status]}</p>
      )}
    </article>
  )
}
