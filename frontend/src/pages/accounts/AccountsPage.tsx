import { useState } from 'react'
import type { Account } from '../../api/types'
import { Link, useSearchParams } from 'react-router'
import { api, errorMessage } from '../../api/client'
import { useUser } from '../../auth/AuthContext'
import { useReferenceData } from '../../data/ReferenceDataContext'
import ConfirmDialog from '../../components/ui/ConfirmDialog'
import EmptyState from '../../components/ui/EmptyState'
import Icon from '../../components/ui/Icon'
import { SkeletonCard } from '../../components/ui/Skeleton'
import { useToast } from '../../components/ui/ToastContext'
import { formatMoney } from '../../utils/format'
import { accountTypeLabel } from '../../utils/labels'
import AccountFormModal from './AccountFormModal'
import styles from './AccountsPage.module.css'

export default function AccountsPage() {
  const { accounts, loaded, reloadAccounts } = useReferenceData()
  const user = useUser()
  const toast = useToast()
  const [params, setParams] = useSearchParams()
  const [editing, setEditing] = useState<Account | null>(null)
  const [deleting, setDeleting] = useState<Account | null>(null)
  const creating = params.get('new') === '1'

  const closeForm = () => {
    setEditing(null)
    if (creating) setParams({}, { replace: true })
  }

  async function saved(account: Account) {
    toast.success(editing ? 'Рахунок оновлено' : `Рахунок «${account.name}» створено`)
    closeForm()
    await reloadAccounts()
  }

  async function toggleArchive(account: Account) {
    try {
      await api.put(`/api/accounts/${account.id}`, {
        name: account.name, type: account.type, currency: account.currency,
        initialBalance: account.initialBalance, isArchived: !account.isArchived,
      })
      toast.success(account.isArchived ? 'Рахунок відновлено' : 'Рахунок заархівовано')
      await reloadAccounts()
    } catch (err) {
      toast.error(errorMessage(err))
    }
  }

  async function remove(account: Account) {
    try {
      await api.delete(`/api/accounts/${account.id}`)
      toast.success('Рахунок видалено')
      await reloadAccounts()
    } catch (err) {
      toast.error(errorMessage(err))
      throw err
    }
  }

  const active = accounts.filter((a) => !a.isArchived)
  const archived = accounts.filter((a) => a.isArchived)

  const card = (a: Account) => (
    <article key={a.id} className={`card ${styles.account} ${a.isArchived ? styles.archived : ''}`}>
      <header className={styles.head}>
        <div>
          <h2 className={styles.name}>{a.name}</h2>
          <p className="muted">{accountTypeLabel(a.type)} · {a.currency}</p>
        </div>
        {a.isArchived && <span className="badge">архів</span>}
      </header>
      <p className={`amount ${styles.balance} ${a.balance < 0 ? 'expense' : ''}`}>{formatMoney(a.balance, a.currency)}</p>
      <footer className={styles.actions}>
        <Link className="btn btn-sm btn-ghost" to={`/transactions?accountId=${a.id}`}>Операції</Link>
        <span className="spacer" />
        <button type="button" className="icon-btn" onClick={() => setEditing(a)} aria-label={`Редагувати ${a.name}`}>
          <Icon name="edit" size={16} />
        </button>
        <button type="button" className="icon-btn" onClick={() => toggleArchive(a)}
          aria-label={a.isArchived ? `Відновити ${a.name}` : `Архівувати ${a.name}`} title={a.isArchived ? 'Відновити' : 'Архівувати'}>
          <Icon name="archive" size={16} />
        </button>
        {!a.hasTransactions && (
          <button type="button" className="icon-btn" onClick={() => setDeleting(a)} aria-label={`Видалити ${a.name}`}>
            <Icon name="trash" size={16} />
          </button>
        )}
      </footer>
    </article>
  )

  return (
    <section className="page">
      <div className="page-header">
        <h1>Рахунки</h1>
        <button type="button" className="btn btn-primary" onClick={() => setParams({ new: '1' })}>
          <Icon name="plus" size={18} /> Новий рахунок
        </button>
      </div>

      {!loaded && <div className="grid-cards"><SkeletonCard /><SkeletonCard /><SkeletonCard /></div>}

      {loaded && accounts.length === 0 && (
        <EmptyState
          title="Створіть перший рахунок, щоб почати облік"
          text="Картка, готівка чи депозит: у кожного рахунку своя валюта і баланс."
          action={<button type="button" className="btn btn-primary" onClick={() => setParams({ new: '1' })}>Створити рахунок</button>}
        />
      )}

      {active.length > 0 && <div className="grid-cards">{active.map(card)}</div>}

      {archived.length > 0 && (
        <>
          <h2>Архів</h2>
          <div className="grid-cards">{archived.map(card)}</div>
        </>
      )}

      {(creating || editing) && (
        <AccountFormModal account={editing} defaultCurrency={user.settings.baseCurrency} onSaved={saved} onClose={closeForm} />
      )}
      {deleting && (
        <ConfirmDialog
          title="Видалити рахунок?"
          message={`Рахунок «${deleting.name}» буде видалено.`}
          onConfirm={() => remove(deleting)}
          onClose={() => setDeleting(null)}
        />
      )}
    </section>
  )
}
