import { Link } from 'react-router'
import { api } from '../../api/client'
import type { SaveTransactionRequest, SaveTransactionResponse, Transaction } from '../../api/types'
import { useReferenceData } from '../../data/ReferenceDataContext'
import Modal from '../ui/Modal'
import { useToast } from '../ui/ToastContext'
import TransactionForm from './TransactionForm'
import { rememberCategory } from './recentCategories'

/** Create or edit an operation. Used from the top bar, the FAB and the transactions list. */
interface QuickAddModalProps {
  /** The operation to edit; omitted to create a new one. */
  transaction?: Transaction | null
  onClose: () => void
}

export default function QuickAddModal({ transaction, onClose }: QuickAddModalProps) {
  const { accounts, categories, activeAccounts, notifyTransactionsChanged } = useReferenceData()
  const toast = useToast()
  const editing = Boolean(transaction)

  async function save(payload: SaveTransactionRequest) {
    const result = transaction
      ? await api.put<SaveTransactionResponse>(`/api/transactions/${transaction.id}`, payload)
      : await api.post<SaveTransactionResponse>('/api/transactions', payload)
    rememberCategory(payload.categoryId)
    toast.success(editing ? 'Операцію оновлено' : 'Операцію додано')
    result.warnings?.forEach((w) => toast.warning(w))
    notifyTransactionsChanged()
    onClose()
  }

  if (!editing && activeAccounts.length === 0) {
    return (
      <Modal title="Нова операція" onClose={onClose} size="sm">
        <div className="form-grid">
          <p>Створіть перший рахунок, щоб почати облік.</p>
          <Link to="/accounts?new=1" className="btn btn-primary" onClick={onClose} data-autofocus>Створити рахунок</Link>
        </div>
      </Modal>
    )
  }

  return (
    <Modal
      title={editing ? 'Редагувати операцію' : 'Нова операція'}
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn" onClick={onClose}>Скасувати</button>
          <button type="submit" form="quick-add" className="btn btn-primary">Зберегти</button>
        </>
      }
    >
      <TransactionForm id="quick-add" accounts={accounts} categories={categories} initial={transaction} onSubmit={save} />
    </Modal>
  )
}
