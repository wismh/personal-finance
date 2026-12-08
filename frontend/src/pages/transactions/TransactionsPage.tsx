import { useState } from 'react'
import { useSearchParams } from 'react-router'
import { api, errorMessage, toQuery } from '../../api/client'
import type { PagedResult, Transaction, TransactionSort, TransactionType } from '../../api/types'
import { useUser } from '../../auth/AuthContext'
import { useReferenceData } from '../../data/ReferenceDataContext'
import { useAsync } from '../../hooks/useAsync'
import { useIsMobile } from '../../hooks/useMediaQuery'
import ConfirmDialog from '../../components/ui/ConfirmDialog'
import EmptyState from '../../components/ui/EmptyState'
import Icon from '../../components/ui/Icon'
import { SkeletonRows } from '../../components/ui/Skeleton'
import { useToast } from '../../components/ui/ToastContext'
import QuickAddModal from '../../components/transactions/QuickAddModal'
import TransactionAmount from '../../components/transactions/TransactionAmount'
import TransactionList, { TransactionTitle } from '../../components/transactions/TransactionList'
import { TYPES } from '../../components/transactions/transactionFormLogic'
import { formatDate } from '../../utils/format'
import TransactionsToolbar from './TransactionsToolbar'
import styles from './TransactionsPage.module.css'

const PAGE_SIZE = 20
const FILTER_KEYS = ['search', 'from', 'to', 'type', 'accountId', 'categoryId'] as const
type FilterKey = (typeof FILTER_KEYS)[number]

export default function TransactionsPage() {
  const [params, setParams] = useSearchParams()
  const { accounts, categories, version, notifyTransactionsChanged } = useReferenceData()
  const user = useUser()
  const toast = useToast()
  const isMobile = useIsMobile()
  const [editing, setEditing] = useState<Transaction | null>(null)
  const [deleting, setDeleting] = useState<Transaction | null>(null)

  const filters = Object.fromEntries(FILTER_KEYS.map((k) => [k, params.get(k) ?? ''])) as Record<FilterKey, string>
  const sort = (params.get('sort') ?? 'Date') as TransactionSort
  const desc = params.get('desc') !== 'false'
  const page = Number(params.get('page') ?? 1)
  const query = toQuery({ ...filters, sort, desc, page, pageSize: PAGE_SIZE })

  const { data, loading, error, reload } = useAsync(() => api.get<PagedResult<Transaction>>(`/api/transactions${query}`), [query, version])
  const hasFilters = FILTER_KEYS.some((k) => filters[k])

  function update(changes: Record<string, string | number | null>) {
    const next = new URLSearchParams(params)
    for (const [key, value] of Object.entries(changes)) {
      if (value === '' || value === null || value === undefined) next.delete(key)
      else next.set(key, String(value))
    }
    if (!('page' in changes)) next.delete('page')
    setParams(next, { replace: true })
  }

  function toggleSort(column: TransactionSort) {
    if (sort === column) update({ desc: desc ? 'false' : null, sort: column })
    else update({ sort: column, desc: null })
  }

  async function remove(tx: Transaction) {
    try {
      await api.delete(`/api/transactions/${tx.id}`)
      toast.success('Операцію видалено')
      notifyTransactionsChanged()
    } catch (err) {
      toast.error(errorMessage(err))
      throw err
    }
  }

  const totalPages = data ? Math.max(1, Math.ceil(data.totalCount / data.pageSize)) : 1
  const sortLabel = (column: TransactionSort) => (sort === column ? (desc ? ' ↓' : ' ↑') : '')
  const ariaSort = (column: TransactionSort) => (sort === column ? (desc ? 'descending' : 'ascending') : 'none')

  return (
    <section className="page">
      <div className="page-header">
        <h1>Операції</h1>
        <TransactionsToolbar filters={{ ...filters, type: filters.type as TransactionType | '', sort, desc }} onImported={() => { notifyTransactionsChanged(); reload() }} />
      </div>

      <div className={`card ${styles.filters}`} role="search">
        <div className={`field ${styles.search}`}>
          <label htmlFor="f-search">Пошук</label>
          <div className={styles.searchBox}>
            <Icon name="search" size={16} />
            <input id="f-search" className="input" type="search" placeholder="Опис операції"
              defaultValue={filters.search} key={filters.search}
              onKeyDown={(e) => e.key === 'Enter' && update({ search: e.currentTarget.value.trim() })}
              onBlur={(e) => e.currentTarget.value.trim() !== filters.search && update({ search: e.currentTarget.value.trim() })} />
          </div>
        </div>
        <div className="field">
          <label htmlFor="f-from">Від</label>
          <input id="f-from" type="date" className="input" value={filters.from} onChange={(e) => update({ from: e.target.value })} />
        </div>
        <div className="field">
          <label htmlFor="f-to">До</label>
          <input id="f-to" type="date" className="input" value={filters.to} onChange={(e) => update({ to: e.target.value })} />
        </div>
        <div className="field">
          <label htmlFor="f-type">Тип</label>
          <select id="f-type" className="select" value={filters.type} onChange={(e) => update({ type: e.target.value })}>
            <option value="">Усі</option>
            {TYPES.map((t) => <option key={t.value} value={t.value}>{t.label}</option>)}
          </select>
        </div>
        <div className="field">
          <label htmlFor="f-account">Рахунок</label>
          <select id="f-account" className="select" value={filters.accountId} onChange={(e) => update({ accountId: e.target.value })}>
            <option value="">Усі</option>
            {accounts.map((a) => <option key={a.id} value={a.id}>{a.name}{a.isArchived ? ' (архів)' : ''}</option>)}
          </select>
        </div>
        <div className="field">
          <label htmlFor="f-category">Категорія</label>
          <select id="f-category" className="select" value={filters.categoryId} onChange={(e) => update({ categoryId: e.target.value })}>
            <option value="">Усі</option>
            {categories.map((c) => <option key={c.id} value={c.id}>{c.icon} {c.name}{c.isArchived ? ' (архів)' : ''}</option>)}
          </select>
        </div>
        {hasFilters && (
          <button type="button" className={`btn btn-ghost ${styles.reset}`} onClick={() => setParams({}, { replace: true })}>
            Скинути
          </button>
        )}
      </div>

      {error && <div className="card expense" role="alert">{error.message}</div>}

      {!data && loading && <div className="card"><SkeletonRows /></div>}

      {data && data.totalCount === 0 && (
        hasFilters
          ? <EmptyState icon="search" title="Нічого не знайдено" text="Спробуйте змінити фільтри." />
          : <EmptyState icon="list" title="Операцій ще немає" text="Додайте першу витрату чи дохід кнопкою «Додати транзакцію»." />
      )}

      {data && data.totalCount > 0 && (
        <div className={`card ${styles.tableCard}`} aria-busy={loading}>
          {isMobile ? (
            <TransactionList items={data.items} onSelect={setEditing} />
          ) : (
            <div className="table-wrap">
              <table className="table">
                <thead>
                  <tr>
                    <th scope="col" aria-sort={ariaSort('Date')}>
                      <button type="button" className={styles.sortBtn} onClick={() => toggleSort('Date')}>Дата{sortLabel('Date')}</button>
                    </th>
                    <th scope="col">Операція</th>
                    <th scope="col">Рахунок</th>
                    <th scope="col" className="num" aria-sort={ariaSort('Amount')}>
                      <button type="button" className={styles.sortBtn} onClick={() => toggleSort('Amount')}>Сума{sortLabel('Amount')}</button>
                    </th>
                    <th scope="col"><span className="visually-hidden">Дії</span></th>
                  </tr>
                </thead>
                <tbody>
                  {data.items.map((tx) => (
                    <tr key={tx.id}>
                      <td className="tabular">{formatDate(tx.date, user.settings.dateFormat)}</td>
                      <td><TransactionTitle tx={tx} /></td>
                      <td className="muted">{tx.type === 'Transfer' ? `${tx.accountName} → ${tx.toAccountName}` : tx.accountName}</td>
                      <td className="num"><TransactionAmount tx={tx} /></td>
                      <td className={styles.actions}>
                        <button type="button" className="icon-btn" onClick={() => setEditing(tx)} aria-label={`Редагувати операцію від ${formatDate(tx.date)}`}>
                          <Icon name="edit" size={16} />
                        </button>
                        <button type="button" className="icon-btn" onClick={() => setDeleting(tx)} aria-label={`Видалити операцію від ${formatDate(tx.date)}`}>
                          <Icon name="trash" size={16} />
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}

          <nav className={styles.pagination} aria-label="Сторінки">
            <span className="muted">Усього: {data.totalCount}</span>
            <span className="spacer" />
            <button type="button" className="btn btn-sm" disabled={page <= 1} onClick={() => update({ page: page - 1 })} aria-label="Попередня сторінка">
              <Icon name="chevronLeft" size={16} />
            </button>
            <span className="tabular" aria-current="page">{page} / {totalPages}</span>
            <button type="button" className="btn btn-sm" disabled={page >= totalPages} onClick={() => update({ page: page + 1 })} aria-label="Наступна сторінка">
              <Icon name="chevronRight" size={16} />
            </button>
          </nav>
        </div>
      )}

      {editing && <QuickAddModal transaction={editing} onClose={() => setEditing(null)} />}
      {deleting && (
        <ConfirmDialog
          title="Видалити операцію?"
          message="Операцію буде видалено назавжди, баланс рахунку перерахується."
          onConfirm={() => remove(deleting)}
          onClose={() => setDeleting(null)}
        />
      )}
    </section>
  )
}
