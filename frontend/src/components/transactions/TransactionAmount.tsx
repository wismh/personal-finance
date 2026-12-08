import type { Transaction } from '../../api/types'
import { formatMoney } from '../../utils/format'

/** Signed, coloured amount: −expense, +income, neutral "a → b" for transfers. */
export default function TransactionAmount({ tx, accountId }: { tx: Transaction; accountId?: string }) {
  if (tx.type === 'Transfer') {
    // Seen from the destination account a transfer is money in, from the source it is money out.
    if (accountId && tx.toAccountId === accountId) {
      return <span className="amount income">{formatMoney(tx.toAmount, tx.toCurrency ?? tx.currency, { sign: true })}</span>
    }
    if (accountId) return <span className="amount expense">{formatMoney(-tx.amount, tx.currency)}</span>
    return (
      <span className="amount">
        {formatMoney(tx.amount, tx.currency)}
        {tx.toCurrency !== tx.currency && <span className="muted"> → {formatMoney(tx.toAmount, tx.toCurrency ?? tx.currency)}</span>}
      </span>
    )
  }
  const value = tx.type === 'Income' ? tx.amount : -tx.amount
  return <span className={`amount ${tx.type === 'Income' ? 'income' : 'expense'}`}>{formatMoney(value, tx.currency, { sign: true })}</span>
}
