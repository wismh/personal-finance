import { useMemo, useState, type ChangeEvent } from 'react'
import { api, errorMessage } from '../../api/client'
import type {
  CsvColumnMapping,
  ImportCommitResult,
  ImportPreview,
  ImportPreviewRow,
  ImportRowRequest,
} from '../../api/types'
import { useReferenceData } from '../../data/ReferenceDataContext'
import Modal from '../../components/ui/Modal'
import { formatDate, formatMoney } from '../../utils/format'
import { defaultSelection } from './csv'
import styles from './ImportModal.module.css'

const MAX_BYTES = 5 * 1024 * 1024
const VISIBLE_ROWS = 300
type ColumnKey = keyof CsvColumnMapping
/** Column index per field; '' = not chosen, -1 = explicitly "not in file". */
type Mapping = Record<ColumnKey, number | ''>
interface Defaults {
  expense: string
  income: string
}
interface PreviewInput {
  accountId: string
  file: File | null
  defaults: Defaults
  mapping: Mapping | null
}

const COLUMNS: { key: ColumnKey; label: string; required?: boolean }[] = [
  { key: 'date', label: 'Дата', required: true },
  { key: 'amount', label: 'Сума', required: true },
  { key: 'description', label: 'Опис' },
  { key: 'category', label: 'Категорія' },
  { key: 'type', label: 'Тип' },
]

/**
 * CSV import in two steps: the server parses the file (preview, nothing saved), the user checks the rows,
 * fixes the column mapping or default categories if needed, then confirms; the server imports in one transaction.
 */
/** A row the user may import: it has no errors, so every required field is filled. */
function toRequest(r: ImportPreviewRow): ImportRowRequest | null {
  if (r.date === null || r.type === null || r.amount === null || r.categoryId === null) return null
  return { rowNumber: r.rowNumber, date: r.date, type: r.type, amount: r.amount, categoryId: r.categoryId, description: r.description }
}

interface ImportModalProps {
  onClose: () => void
  onImported: (count: number) => void
}

export default function ImportModal({ onClose, onImported }: ImportModalProps) {
  const { activeAccounts, categories } = useReferenceData()
  const [accountId, setAccountId] = useState(activeAccounts[0]?.id ?? '')
  const [file, setFile] = useState<File | null>(null)
  const [defaults, setDefaults] = useState<Defaults>({ expense: '', income: '' })
  const [mapping, setMapping] = useState<Mapping | null>(null) // column overrides after the first preview
  const [preview, setPreview] = useState<ImportPreview | null>(null)
  const [selected, setSelected] = useState<Set<number>>(new Set())
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const activeCategories = categories.filter((c) => !c.isArchived)
  const categoryById = useMemo(() => new Map(categories.map((c) => [c.id, c])), [categories])
  const account = activeAccounts.find((a) => a.id === accountId)

  async function runPreview(overrides: Partial<PreviewInput> = {}) {
    const next: PreviewInput = { accountId, file, defaults, mapping, ...overrides }
    if (!next.file) return setError('Оберіть CSV-файл')
    if (next.file.size > MAX_BYTES) return setError('Файл більший за 5 МБ')
    const form = new FormData()
    form.append('file', next.file)
    form.append('accountId', next.accountId)
    if (next.defaults.expense) form.append('defaultExpenseCategoryId', next.defaults.expense)
    if (next.defaults.income) form.append('defaultIncomeCategoryId', next.defaults.income)
    for (const { key } of COLUMNS) {
      const value = next.mapping?.[key]
      if (value !== undefined && value !== '') form.append(`${key}Column`, String(value))
    }
    setBusy(true)
    setError(null)
    try {
      const result = await api.post<ImportPreview>('/api/import/preview', form)
      setPreview(result)
      setMapping(Object.fromEntries(COLUMNS.map(({ key }) => [key, result.mapping[key] ?? ''])) as Mapping)
      setSelected(defaultSelection(result.rows))
    } catch (err) {
      setError(errorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  async function commit() {
    if (!preview) return
    const rows = preview.rows
      .filter((r) => selected.has(r.rowNumber))
      .map(toRequest)
      .filter((r): r is ImportRowRequest => r !== null)
    setBusy(true)
    setError(null)
    try {
      const { imported } = await api.post<ImportCommitResult>('/api/import/commit', { accountId, rows })
      onImported(imported)
    } catch (err) {
      setError(errorMessage(err))
      setBusy(false)
    }
  }

  function toggle(rowNumber: number) {
    setSelected((s) => {
      const next = new Set(s)
      if (next.has(rowNumber)) next.delete(rowNumber)
      else next.add(rowNumber)
      return next
    })
  }

  const changeMapping = (key: ColumnKey) => (e: ChangeEvent<HTMLSelectElement>) => {
    // "Not in file" has to be sent explicitly as -1, otherwise the server would detect the column again.
    const value = e.target.value === '' ? -1 : Number(e.target.value)
    const next = { ...(mapping ?? emptyMapping()), [key]: value }
    setMapping(next)
    runPreview({ mapping: next })
  }

  const changeDefault = (key: keyof Defaults) => (e: ChangeEvent<HTMLSelectElement>) => {
    const next = { ...defaults, [key]: e.target.value }
    setDefaults(next)
    if (preview) runPreview({ defaults: next })
  }

  const validCount = preview?.rows.filter((r) => r.errors.length === 0).length ?? 0

  return (
    <Modal
      title="Імпорт операцій з CSV"
      size="lg"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn" onClick={onClose}>Скасувати</button>
          {preview?.mappingComplete ? (
            <button type="button" className="btn btn-primary" onClick={commit} disabled={busy || selected.size === 0}>
              Імпортувати {selected.size}
            </button>
          ) : (
            <button type="button" className="btn btn-primary" onClick={() => runPreview()} disabled={busy || !file || !accountId}>
              {busy ? 'Читаю файл…' : 'Переглянути'}
            </button>
          )}
        </>
      }
    >
      <div className="form-grid">
        {activeAccounts.length === 0 && <p className="warning">Спершу створіть рахунок.</p>}
        <div className={styles.grid}>
          <div className="field">
            <label htmlFor="import-account">Рахунок</label>
            <select id="import-account" className="select" value={accountId} data-autofocus
              onChange={(e) => { setAccountId(e.target.value); if (preview) runPreview({ accountId: e.target.value }) }}>
              {activeAccounts.map((a) => <option key={a.id} value={a.id}>{a.name} ({a.currency})</option>)}
            </select>
          </div>
          <div className="field">
            <label htmlFor="import-file">CSV-файл (до 5 МБ, 10 000 рядків)</label>
            <input id="import-file" type="file" accept=".csv,text/csv" className="input"
              onChange={(e) => { const f = e.target.files?.[0] ?? null; setFile(f); setPreview(null); setMapping(null); if (f) runPreview({ file: f, mapping: null }) }} />
          </div>
          <div className="field">
            <label htmlFor="import-default-expense">Категорія витрат за замовчуванням</label>
            <select id="import-default-expense" className="select" value={defaults.expense} onChange={changeDefault('expense')}>
              <option value="">— не вказано —</option>
              {activeCategories.filter((c) => c.type === 'Expense').map((c) => <option key={c.id} value={c.id}>{c.icon} {c.name}</option>)}
            </select>
          </div>
          <div className="field">
            <label htmlFor="import-default-income">Категорія доходів за замовчуванням</label>
            <select id="import-default-income" className="select" value={defaults.income} onChange={changeDefault('income')}>
              <option value="">— не вказано —</option>
              {activeCategories.filter((c) => c.type === 'Income').map((c) => <option key={c.id} value={c.id}>{c.icon} {c.name}</option>)}
            </select>
          </div>
        </div>
        <p className="muted">
          Від'ємна сума — витрата, додатна — дохід (або колонка «Тип»). Категорії зіставляються за назвою, решта отримує категорію за замовчуванням.
        </p>

        {error && <p role="alert" className="field-error">{error}</p>}

        {preview && (
          <fieldset className={styles.mapping}>
            <legend className="field-label">Відповідність колонок (роздільник «{preview.delimiter}»)</legend>
            {COLUMNS.map(({ key, label, required }) => (
              <div className="field" key={key}>
                <label htmlFor={`map-${key}`}>{label}{required && ' *'}</label>
                <select id={`map-${key}`} className="select" value={mapping?.[key] === -1 ? '' : mapping?.[key] ?? ''} onChange={changeMapping(key)}>
                  <option value="">— немає —</option>
                  {preview.headers.map((h, i) => <option key={i} value={i}>{h || `Колонка ${i + 1}`}</option>)}
                </select>
              </div>
            ))}
          </fieldset>
        )}

        {preview && !preview.mappingComplete && (
          <p className="warning" role="status">Не вдалося визначити колонки з датою та сумою. Оберіть їх вище.</p>
        )}

        {preview?.mappingComplete && (
          <>
            <p role="status" className={styles.summary}>
              Рядків: <strong>{preview.totalRows}</strong> · коректних: <strong>{validCount}</strong>
              {preview.duplicateRows > 0 && <> · можливих дублікатів: <strong className="warning">{preview.duplicateRows}</strong></>}
              {' · '}обрано: <strong>{selected.size}</strong>
            </p>
            <div className={`table-wrap ${styles.tableWrap}`}>
              <table className="table">
                <thead>
                  <tr>
                    <th scope="col"><span className="visually-hidden">Імпортувати</span></th>
                    <th scope="col">Рядок</th>
                    <th scope="col">Дата</th>
                    <th scope="col">Опис</th>
                    <th scope="col">Категорія</th>
                    <th scope="col" className="num">Сума</th>
                  </tr>
                </thead>
                <tbody>
                  {preview.rows.slice(0, VISIBLE_ROWS).map((r) => {
                    const invalid = r.errors.length > 0
                    const category = r.categoryId ? categoryById.get(r.categoryId) : undefined
                    return (
                      <tr key={r.rowNumber} className={invalid ? styles.invalid : r.isDuplicate ? styles.duplicate : ''}>
                        <td>
                          <input type="checkbox" checked={selected.has(r.rowNumber)} disabled={invalid} onChange={() => toggle(r.rowNumber)}
                            aria-label={`Імпортувати рядок ${r.rowNumber}`} />
                        </td>
                        <td>{r.rowNumber}</td>
                        <td>{r.date ? formatDate(r.date) : '—'}</td>
                        <td>
                          {r.description ?? ''}
                          {invalid && <span className={styles.error}>{r.errors.join('; ')}</span>}
                          {r.isDuplicate && <span className="badge badge-warning">можливий дублікат</span>}
                        </td>
                        <td>{category ? `${category.icon} ${category.name}` : '—'}</td>
                        <td className={`num amount ${r.type === 'Income' ? 'income' : r.type === 'Expense' ? 'expense' : ''}`}>
                          {r.amount != null ? formatMoney(r.type === 'Expense' ? -r.amount : r.amount, account?.currency ?? 'UAH', { sign: r.type === 'Income' }) : '—'}
                        </td>
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>
            {preview.rows.length > VISIBLE_ROWS && (
              <p className="muted">Показано перші {VISIBLE_ROWS} рядків; обрані рядки поза списком теж буде імпортовано.</p>
            )}
          </>
        )}
      </div>
    </Modal>
  )
}

function emptyMapping(): Mapping {
  return { date: '', amount: '', description: '', category: '', type: '' }
}
