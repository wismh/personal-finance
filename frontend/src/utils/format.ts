const moneyFormatters = new Map<string, Intl.NumberFormat>()

function moneyFormatter(currency: string): Intl.NumberFormat {
  let formatter = moneyFormatters.get(currency)
  if (!formatter) {
    formatter = new Intl.NumberFormat('uk-UA', {
      style: 'currency',
      currency,
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    })
    moneyFormatters.set(currency, formatter)
  }
  return formatter
}

/** "1 234,56 ₴". With `sign: true` positive values get "+" and negative a real minus sign. */
export function formatMoney(
  amount: number | null | undefined,
  currency = 'UAH',
  { sign = false }: { sign?: boolean } = {},
): string {
  const value = Number(amount ?? 0)
  const text = moneyFormatter(currency).format(Math.abs(value))
  if (value < 0) return `−${text}`
  if (sign && value > 0) return `+${text}`
  return text
}

/** Compact number for chart axes: 12 500 -> "12,5 тис." */
export function formatCompact(value: number): string {
  return new Intl.NumberFormat('uk-UA', { notation: 'compact', maximumFractionDigits: 1 }).format(value)
}

export function formatPercent(value: number, digits = 0): string {
  return `${Number(value).toFixed(digits).replace('.', ',')}%`
}

/** Formats an ISO date ("2026-03-05") without going through Date, so time zones cannot shift the day. */
export function formatDate(iso: string | null | undefined, format = 'dd.MM.yyyy'): string {
  if (!iso) return ''
  const [y, m, d] = iso.slice(0, 10).split('-')
  switch (format) {
    case 'yyyy-MM-dd':
      return `${y}-${m}-${d}`
    case 'MM/dd/yyyy':
      return `${m}/${d}/${y}`
    default:
      return `${d}.${m}.${y}`
  }
}

const monthNames = ['січ', 'лют', 'бер', 'квіт', 'трав', 'черв', 'лип', 'серп', 'вер', 'жовт', 'лист', 'груд']
const monthNamesFull = [
  'Січень', 'Лютий', 'Березень', 'Квітень', 'Травень', 'Червень',
  'Липень', 'Серпень', 'Вересень', 'Жовтень', 'Листопад', 'Грудень',
]

function datePart(text: string, index: number): number {
  return Number(text.split('-')[index])
}

/** "2026-03" -> "Березень 2026" */
export function formatMonth(yearMonth: string): string {
  return `${monthNamesFull[datePart(yearMonth, 1) - 1]} ${datePart(yearMonth, 0)}`
}

/** "2026-03-05" -> "5 бер" */
export function formatShortDate(iso: string): string {
  return `${datePart(iso, 2)} ${monthNames[datePart(iso, 1) - 1]}`
}

/** "2026-03" -> "бер 26" */
export function formatShortMonth(yearMonth: string): string {
  return `${monthNames[datePart(yearMonth, 1) - 1]} ${String(datePart(yearMonth, 0)).slice(2)}`
}

// Regular, no-break and narrow no-break spaces (Intl uses the last two as group separators).
const SPACES = new RegExp(`[ \\t${String.fromCharCode(0xa0, 0x202f)}]`, 'g')

/** Parses user input like "1 234,5" or "1234.50"; returns NaN when it is not a number. */
export function parseAmount(input: string | number | null | undefined): number {
  if (typeof input === 'number') return input
  const normalized = String(input ?? '').replace(SPACES, '').replace(',', '.')
  if (!/^-?\d+(\.\d+)?$/.test(normalized)) return Number.NaN
  return Number(normalized)
}

/** Ukrainian plural form: plural(2, ['операція', 'операції', 'операцій']) -> "операції". */
export function plural(n: number, [one, few, many]: readonly [string, string, string]): string {
  const abs = Math.abs(n) % 100
  const last = abs % 10
  if (abs > 10 && abs < 20) return many
  if (last === 1) return one
  if (last >= 2 && last <= 4) return few
  return many
}
