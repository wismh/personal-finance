import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi } from 'vitest'
import type { ImportPreview, ImportPreviewRow, ImportRowRequest } from '../../api/types'
import ImportModal from './ImportModal'
import { defaultSelection, fileNameFrom } from './csv'

const post = vi.fn()
vi.mock('../../api/client', () => ({ api: { post: (...args: unknown[]) => post(...args) } }))
vi.mock('../../data/ReferenceDataContext', () => ({
  useReferenceData: () => ({
    activeAccounts: [{ id: 'acc', name: 'Картка', currency: 'UAH' }],
    categories: [
      { id: 'food', name: 'Продукти', type: 'Expense', icon: '🛒', isArchived: false },
      { id: 'salary', name: 'Зарплата', type: 'Income', icon: '💼', isArchived: false },
    ],
  }),
}))

const row = (rowNumber: number, extra: Partial<ImportPreviewRow> = {}): ImportPreviewRow => ({
  rowNumber, date: '2026-03-05', type: 'Expense', amount: 100, description: `Рядок ${rowNumber}`, categoryId: 'food', errors: [], isDuplicate: false, ...extra,
})

const preview: ImportPreview = {
  headers: ['Дата', 'Сума', 'Опис'],
  delimiter: ';',
  mapping: { date: 0, amount: 1, description: 2, category: null, type: null },
  mappingComplete: true,
  totalRows: 3,
  validRows: 2,
  duplicateRows: 1,
  rows: [row(2), row(3, { isDuplicate: true }), row(4, { errors: ['Некоректна сума «abc»'], amount: null, type: null, categoryId: null })],
}

describe('ImportModal', () => {
  beforeEach(() => post.mockReset())

  it('previews the file, preselects valid non-duplicate rows and imports the chosen ones', async () => {
    const onImported = vi.fn()
    post.mockResolvedValueOnce(preview).mockResolvedValueOnce({ imported: 2 })
    const user = userEvent.setup()
    render(<ImportModal onClose={() => {}} onImported={onImported} />)

    await user.upload(screen.getByLabelText(/CSV-файл/), new File(['Дата;Сума\n'], 'bank.csv', { type: 'text/csv' }))

    expect(await screen.findByText('Некоректна сума «abc»')).toBeInTheDocument()
    const [url, form] = post.mock.calls[0] as [string, FormData]
    expect(url).toBe('/api/import/preview')
    expect(form.get('accountId')).toBe('acc')
    expect(screen.getByLabelText('Імпортувати рядок 2')).toBeChecked()
    expect(screen.getByLabelText('Імпортувати рядок 3')).not.toBeChecked()
    expect(screen.getByLabelText('Імпортувати рядок 4')).toBeDisabled()
    expect(within(screen.getByRole('table')).getByText('можливий дублікат')).toBeInTheDocument()

    await user.click(screen.getByLabelText('Імпортувати рядок 3'))
    await user.click(screen.getByRole('button', { name: 'Імпортувати 2' }))

    const [commitUrl, body] = post.mock.calls[1] as [string, { accountId: string; rows: ImportRowRequest[] }]
    expect(commitUrl).toBe('/api/import/commit')
    expect(body.accountId).toBe('acc')
    expect(body.rows.map((r) => r.rowNumber)).toEqual([2, 3])
    expect(onImported).toHaveBeenCalledWith(2)
  })

  it('asks for the columns when they cannot be detected', async () => {
    post.mockResolvedValueOnce({ ...preview, mappingComplete: false, mapping: { date: null, amount: null }, rows: [] })
    const user = userEvent.setup()
    render(<ImportModal onClose={() => {}} onImported={() => {}} />)

    await user.upload(screen.getByLabelText(/CSV-файл/), new File(['a;b\n'], 'x.csv', { type: 'text/csv' }))

    expect(await screen.findByText(/Оберіть їх вище/)).toBeInTheDocument()
    post.mockResolvedValueOnce(preview)
    await user.selectOptions(screen.getByLabelText('Дата *'), '0')
    expect((post.mock.calls[1]?.[1] as FormData).get('dateColumn')).toBe('0')
  })
})

describe('import helpers', () => {
  it('selects only valid rows that are not duplicates', () => {
    expect([...defaultSelection(preview.rows)]).toEqual([2])
  })

  it('reads the file name from Content-Disposition', () => {
    expect(fileNameFrom("attachment; filename=transactions.csv; filename*=UTF-8''transactions-2026-03-05.csv", 'x')).toBe('transactions-2026-03-05.csv')
    expect(fileNameFrom('attachment; filename="a.csv"', 'x')).toBe('a.csv')
    expect(fileNameFrom(null, 'x')).toBe('x')
  })
})
