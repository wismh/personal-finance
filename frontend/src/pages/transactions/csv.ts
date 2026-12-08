import { apiFetchRaw, toQuery } from '../../api/client'
import type { ImportPreviewRow, TransactionFilter } from '../../api/types'

/** File name from a Content-Disposition header (RFC 5987 filename* first). */
export function fileNameFrom(disposition: string | null, fallback: string): string {
  if (!disposition) return fallback
  const star = /filename\*=UTF-8''([^;]+)/i.exec(disposition)
  if (star?.[1]) return decodeURIComponent(star[1])
  const plain = /filename="?([^";]+)"?/i.exec(disposition)
  return plain?.[1] ?? fallback
}

/**
 * Downloads the CSV export. It goes through apiFetch (not a plain link) because the API needs the
 * Authorization header and may have to refresh the access token first.
 */
export async function downloadExport(filters: TransactionFilter): Promise<void> {
  const { from, to, type, accountId, categoryId, search, sort, desc } = filters
  const response = await apiFetchRaw(
    `/api/transactions/export${toQuery({ from, to, type, accountId, categoryId, search, sort, desc })}`,
  )
  const blob = await response.blob()
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = fileNameFrom(response.headers.get('content-disposition'), 'transactions.csv')
  document.body.append(link)
  link.click()
  link.remove()
  setTimeout(() => URL.revokeObjectURL(url), 1000)
}

/** Import preview rows checked by default: valid and not a likely duplicate. */
export function defaultSelection(rows: ImportPreviewRow[]): Set<number> {
  return new Set(rows.filter((r) => r.errors.length === 0 && !r.isDuplicate).map((r) => r.rowNumber))
}
