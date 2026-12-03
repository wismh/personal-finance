import { usePeriod } from '../../data/PeriodContext.jsx'
import { addMonths, currentMonth } from '../../utils/dates.js'
import { formatMonth } from '../../utils/format.js'
import Icon from '../ui/Icon.jsx'
import styles from './MonthPicker.module.css'

export default function MonthPicker() {
  const { month, setMonth } = usePeriod()
  const isCurrent = month === currentMonth()
  return (
    <div className={styles.picker} role="group" aria-label="Період">
      <button type="button" className="icon-btn" onClick={() => setMonth(addMonths(month, -1))} aria-label="Попередній місяць">
        <Icon name="chevronLeft" size={18} />
      </button>
      <span className={styles.label} aria-live="polite">{formatMonth(month)}</span>
      <button type="button" className="icon-btn" onClick={() => setMonth(addMonths(month, 1))} aria-label="Наступний місяць">
        <Icon name="chevronRight" size={18} />
      </button>
      {!isCurrent && (
        <button type="button" className={`btn btn-sm btn-ghost ${styles.today}`} onClick={() => setMonth(currentMonth())}>
          Поточний
        </button>
      )}
    </div>
  )
}
