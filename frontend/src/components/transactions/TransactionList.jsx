import { useAuth } from '../../auth/AuthContext.jsx'
import { formatDate } from '../../utils/format.js'
import Icon from '../ui/Icon.jsx'
import TransactionAmount from './TransactionAmount.jsx'
import styles from './TransactionList.module.css'

export function TransactionTitle({ tx }) {
  if (tx.type === 'Transfer') {
    return (
      <span className={styles.title}>
        <span className={styles.icon} aria-hidden="true"><Icon name="swap" size={16} /></span>
        <span>
          <span className={styles.name}>{tx.description || 'Переказ'}</span>
          <span className={styles.sub}>{tx.accountName} → {tx.toAccountName}</span>
        </span>
      </span>
    )
  }
  return (
    <span className={styles.title}>
      <span className={styles.icon} style={{ background: `${tx.categoryColor}22`, color: tx.categoryColor }} aria-hidden="true">
        {tx.categoryIcon || tx.categoryName?.[0]}
      </span>
      <span>
        <span className={styles.name}>
          {tx.description || tx.categoryName}
          {tx.isRecurring && <span className="badge" style={{ marginLeft: 6 }}>регулярна</span>}
        </span>
        <span className={styles.sub}>{tx.description ? `${tx.categoryName} · ${tx.accountName}` : tx.accountName}</span>
      </span>
    </span>
  )
}

/** Compact list used on the dashboard and on narrow screens. */
export default function TransactionList({ items, onSelect }) {
  const { user } = useAuth()
  return (
    <ul className={styles.list}>
      {items.map((tx) => (
        <li key={tx.id}>
          <button type="button" className={styles.row} onClick={() => onSelect?.(tx)} disabled={!onSelect}>
            <TransactionTitle tx={tx} />
            <span className={styles.right}>
              <TransactionAmount tx={tx} />
              <span className={styles.sub}>{formatDate(tx.date, user?.settings.dateFormat)}</span>
            </span>
          </button>
        </li>
      ))}
    </ul>
  )
}
