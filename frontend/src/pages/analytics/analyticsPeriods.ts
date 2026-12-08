import type { Granularity, IsoDate, TimeseriesPoint } from '../../api/types'
import type { TrendPoint } from '../../components/charts/TrendChart'
import { addMonths, monthRange } from '../../utils/dates'
import { formatMonth, formatShortDate, formatShortMonth } from '../../utils/format'

export type PeriodKey = 'month' | '3m' | '6m' | '12m'

export const PERIODS: { value: PeriodKey; label: string; months: number }[] = [
  { value: 'month', label: 'Місяць', months: 1 },
  { value: '3m', label: '3 місяці', months: 3 },
  { value: '6m', label: '6 місяців', months: 6 },
  { value: '12m', label: 'Рік', months: 12 },
]

/** Date range and series granularity for a period ending with the month picked in the top bar. */
export function resolvePeriod(
  period: PeriodKey,
  month: string,
): { from: IsoDate; to: IsoDate; granularity: Granularity } {
  const months = PERIODS.find((p) => p.value === period)?.months ?? 1
  const from = monthRange(addMonths(month, -(months - 1))).from
  const { to } = monthRange(month)
  return { from, to, granularity: months === 1 ? 'Day' : 'Month' }
}

/** Timeseries points from the API → chart points with short axis labels and full labels for tooltips. */
export function toChartPoints(points: TimeseriesPoint[], granularity: Granularity): TrendPoint[] {
  return points.map((p) =>
    granularity === 'Day'
      ? { label: String(Number(p.period.slice(8, 10))), fullLabel: formatShortDate(p.period), income: p.income, expense: p.expense }
      : { label: formatShortMonth(p.period.slice(0, 7)), fullLabel: formatMonth(p.period.slice(0, 7)), income: p.income, expense: p.expense },
  )
}
