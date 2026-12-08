const pad = (n: number) => String(n).padStart(2, '0')

/** Splits "YYYY-MM" (or the start of "YYYY-MM-DD") into numbers. */
function parseYearMonth(yearMonth: string): [year: number, month: number] {
  const [y = 0, m = 1] = yearMonth.split('-').map(Number)
  return [y, m]
}

/** Local calendar date as "YYYY-MM-DD". */
export function toIsoDate(date: Date): string {
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`
}

export function todayIso(): string {
  return toIsoDate(new Date())
}

export function currentMonth(): string {
  return todayIso().slice(0, 7)
}

/** First and last day of a "YYYY-MM" month. */
export function monthRange(yearMonth: string): { from: string; to: string } {
  const [y, m] = parseYearMonth(yearMonth)
  const last = new Date(y, m, 0).getDate()
  return { from: `${yearMonth}-01`, to: `${yearMonth}-${pad(last)}` }
}

export function addMonths(yearMonth: string, delta: number): string {
  const [y, m] = parseYearMonth(yearMonth)
  const d = new Date(y, m - 1 + delta, 1)
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}`
}
