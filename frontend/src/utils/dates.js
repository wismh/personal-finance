const pad = (n) => String(n).padStart(2, '0')

/** Local calendar date as "YYYY-MM-DD". */
export function toIsoDate(date) {
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`
}

export function todayIso() {
  return toIsoDate(new Date())
}

export function currentMonth() {
  return todayIso().slice(0, 7)
}

/** First and last day of a "YYYY-MM" month. */
export function monthRange(yearMonth) {
  const [y, m] = yearMonth.split('-').map(Number)
  const last = new Date(y, m, 0).getDate()
  return { from: `${yearMonth}-01`, to: `${yearMonth}-${pad(last)}` }
}

export function addMonths(yearMonth, delta) {
  const [y, m] = yearMonth.split('-').map(Number)
  const d = new Date(y, m - 1 + delta, 1)
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}`
}
