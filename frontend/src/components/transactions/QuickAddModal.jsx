import { Link } from 'react-router'
import { api } from '../../api/client.js'
import { useReferenceData } from '../../data/ReferenceDataContext.jsx'
import Modal from '../ui/Modal.jsx'
import { useToast } from '../ui/ToastContext.jsx'
import TransactionForm from './TransactionForm.jsx'
import { rememberCategory } from './recentCategories.js'

/** Create or edit an operation. Used from the top bar, the FAB and the transactions list. */
export default function QuickAddModal({ transaction, onClose }) {
  const { accounts, categories, activeAccounts, notifyTransactionsChanged } = useReferenceData()
  const toast = useToast()
  const editing = Boolean(transaction)

  async function save(payload) {
    const result = editing
      ? await api.put(`/api/transactions/${transaction.id}`, payload)
      : await api.post('/api/transactions', payload)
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
