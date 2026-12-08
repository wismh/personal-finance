import type { BudgetStatus } from '../../api/types'
import styles from './ProgressBar.module.css'

const statusLabels: Record<BudgetStatus, string> = { Ok: 'в межах ліміту', Warning: 'наближається до ліміту', Exceeded: 'ліміт перевищено' }

interface ProgressBarProps {
  percent: number
  status?: BudgetStatus
  label?: string
}

export default function ProgressBar({ percent, status = 'Ok', label }: ProgressBarProps) {
  const width = Math.min(100, Math.max(0, percent))
  return (
    <div
      className={`${styles.track} ${styles[status.toLowerCase()]}`}
      role="progressbar"
      aria-valuemin={0}
      aria-valuemax={100}
      aria-valuenow={Math.round(Math.min(percent, 100))}
      aria-valuetext={`${percent}%, ${statusLabels[status]}`}
      aria-label={label}
    >
      <span className={styles.bar} style={{ width: `${width}%` }} />
    </div>
  )
}
