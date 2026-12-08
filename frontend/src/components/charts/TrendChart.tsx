import { formatCompact, formatMoney } from '../../utils/format'
import { labelIndexes, niceScale } from './chartMath'
import { useElementWidth } from './useElementWidth'
import styles from './Charts.module.css'

export interface TrendPoint {
  label: string
  fullLabel?: string
  income: number
  expense: number
}

const SERIES: { key: 'income' | 'expense'; label: string; color: string }[] = [
  { key: 'income', label: 'Доходи', color: 'var(--income)' },
  { key: 'expense', label: 'Витрати', color: 'var(--expense)' },
]

/**
 * Income vs expense over time as grouped bars or lines. `points`: [{ label, fullLabel, income, expense }].
 * A visually hidden table repeats the numbers for screen readers.
 */
interface TrendChartProps {
  points: TrendPoint[]
  currency: string
  variant?: 'bar' | 'line'
  height?: number
  title?: string
  showLegend?: boolean
}

export default function TrendChart({
  points,
  currency,
  variant = 'bar',
  height = 240,
  title,
  showLegend = true,
}: TrendChartProps) {
  const [ref, width] = useElementWidth()
  const pad = { top: 12, right: 8, bottom: 26, left: 48 }
  const innerW = width - pad.left - pad.right
  const innerH = height - pad.top - pad.bottom
  const { max, ticks } = niceScale(Math.max(0, ...points.flatMap((p) => [p.income, p.expense])))
  const y = (v: number) => pad.top + innerH - (v / max) * innerH
  const band = innerW / Math.max(points.length, 1)
  const xCenter = (i: number) => pad.left + band * i + band / 2
  const barW = Math.max(2, Math.min(18, (band * 0.7) / 2))
  const shown = new Set(labelIndexes(points.length, Math.max(2, Math.floor(innerW / 56))))

  return (
    <div ref={ref} className={styles.trend}>
      {showLegend && (
        <ul className={styles.legend} aria-hidden="true">
          {SERIES.map((s) => (
            <li key={s.key}><span className="dot" style={{ background: s.color }} />{s.label}</li>
          ))}
        </ul>
      )}
      <svg width={width} height={height} viewBox={`0 0 ${width} ${height}`} aria-hidden="true" className={styles.svg}>
        {ticks.map((t) => (
          <g key={t}>
            <line x1={pad.left} x2={width - pad.right} y1={y(t)} y2={y(t)} stroke="var(--border)" strokeDasharray={t === 0 ? undefined : '3 3'} />
            <text x={pad.left - 6} y={y(t)} dy="0.32em" textAnchor="end" className={styles.axis}>{formatCompact(t)}</text>
          </g>
        ))}
        {variant === 'bar'
          ? points.map((p, i) => (
              <g key={p.label + i}>
                {SERIES.map((s, k) => {
                  const value = p[s.key]
                  const top = y(value)
                  return (
                    <rect key={s.key} x={xCenter(i) - barW + k * barW} y={top} width={barW - 1} height={Math.max(0, pad.top + innerH - top)}
                      rx={Math.min(3, barW / 3)} fill={s.color}>
                      <title>{`${p.fullLabel ?? p.label} · ${s.label}: ${formatMoney(value, currency)}`}</title>
                    </rect>
                  )
                })}
              </g>
            ))
          : SERIES.map((s) => (
              <g key={s.key}>
                <polyline fill="none" stroke={s.color} strokeWidth="2" strokeLinejoin="round"
                  points={points.map((p, i) => `${xCenter(i)},${y(p[s.key])}`).join(' ')} />
                {points.map((p, i) => (
                  <circle key={i} cx={xCenter(i)} cy={y(p[s.key])} r={points.length > 40 ? 0 : 3} fill={s.color}>
                    <title>{`${p.fullLabel ?? p.label} · ${s.label}: ${formatMoney(p[s.key], currency)}`}</title>
                  </circle>
                ))}
              </g>
            ))}
        {points.map((p, i) => shown.has(i) && (
          <text key={i} x={xCenter(i)} y={height - 8} textAnchor="middle" className={styles.axis}>{p.label}</text>
        ))}
      </svg>
      {/* Tables ignore height: 1px, so the hidden copy is wrapped in a div. */}
      <div className="visually-hidden">
      <table>
        {title && <caption>{title}</caption>}
        <thead><tr><th scope="col">Період</th><th scope="col">Доходи</th><th scope="col">Витрати</th></tr></thead>
        <tbody>
          {points.map((p, i) => (
            <tr key={i}><th scope="row">{p.fullLabel ?? p.label}</th><td>{formatMoney(p.income, currency)}</td><td>{formatMoney(p.expense, currency)}</td></tr>
          ))}
        </tbody>
      </table>
      </div>
    </div>
  )
}
