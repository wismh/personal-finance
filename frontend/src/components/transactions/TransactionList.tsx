import type { Transaction } from '../../api/types'
import { useAuth } from '../../auth/AuthContext'
import { formatDate } from '../../utils/format'
import Icon from '../ui/Icon'
import TransactionAmount from './TransactionAmount'
import styles from './TransactionList.module.css'

export function TransactionTitle({ tx }: { tx: Transaction }) {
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
      <span className={styles.icon} style={{ background: `${tx.categoryColor}22`, color: tx.categoryColor ?? undefined }} aria-hidden="true">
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
interface TransactionListProps {
  items: Transaction[]
  onSelect?: (tx: Transaction) => void
}

export default function TransactionList({ items, onSelect }: TransactionListProps) {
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
