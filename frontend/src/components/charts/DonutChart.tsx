import { donutSegments } from './chartMath'
import styles from './Charts.module.css'

/**
 * Donut of shares. `items`: [{ id, label, value, color }]. The centre shows `centerValue` / `centerLabel`.
 * Screen readers get the summary in aria-label; the legend/table next to it carries the exact numbers.
 */
export interface DonutItem {
  id?: string
  label: string
  value: number
  color: string
}

interface DonutChartProps {
  items: DonutItem[]
  centerLabel?: string
  centerValue?: string
  size?: number
  label?: string
}

export default function DonutChart({ items, centerLabel, centerValue, size = 200, label }: DonutChartProps) {
  const stroke = size * 0.14
  const radius = (size - stroke) / 2
  const circumference = 2 * Math.PI * radius
  const segments = donutSegments(items.map((i) => i.value), circumference)
  const summary = label ?? items.map((i) => i.label).join(', ')

  return (
    <figure className={styles.donut} style={{ width: size, height: size }}>
      <svg viewBox={`0 0 ${size} ${size}`} width={size} height={size} role="img" aria-label={summary}>
        <circle cx={size / 2} cy={size / 2} r={radius} fill="none" stroke="var(--surface-muted)" strokeWidth={stroke} />
        <g transform={`rotate(-90 ${size / 2} ${size / 2})`}>
          {segments.map((s, i) => {
            const item = items[i]!
            return (
            <circle
              key={item.id ?? i}
              cx={size / 2}
              cy={size / 2}
              r={radius}
              fill="none"
              stroke={item.color}
              strokeWidth={stroke}
              strokeDasharray={`${s.length} ${circumference - s.length}`}
              strokeDashoffset={-s.offset}
            >
              <title>{`${item.label}: ${Math.round(s.share * 1000) / 10}%`}</title>
            </circle>
            )
          })}
        </g>
      </svg>
      {(centerValue || centerLabel) && (
        <figcaption className={styles.donutCenter} aria-hidden="true">
          {centerLabel && <span className={styles.donutLabel}>{centerLabel}</span>}
          {centerValue && <span className={`amount ${styles.donutValue}`}>{centerValue}</span>}
        </figcaption>
      )}
    </figure>
  )
}
