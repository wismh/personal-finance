/** Rounds `value` up to a "nice" axis maximum (1, 2, 2.5, 5 × 10^n) and returns evenly spaced ticks from 0. */
export function niceScale(value, tickCount = 4) {
  if (!(value > 0)) return { max: 1, ticks: [0, 1] }
  const rawStep = value / tickCount
  const magnitude = 10 ** Math.floor(Math.log10(rawStep))
  const step = [1, 2, 2.5, 5, 10].map((m) => m * magnitude).find((s) => s >= rawStep)
  const max = step * Math.ceil(value / step)
  const ticks = []
  for (let t = 0; t <= max + step / 2; t += step) ticks.push(Number(t.toFixed(10)))
  return { max, ticks }
}

/**
 * Donut segments as stroke-dasharray values on a circle of circumference `circumference`.
 * Each segment is shortened by `gap` so neighbours stay visually separate (tiny ones keep at least 1px).
 */
export function donutSegments(values, circumference, gap = 2) {
  const total = values.reduce((sum, v) => sum + Math.max(0, v), 0)
  if (total <= 0) return []
  let offset = 0
  return values.map((v) => {
    const length = (Math.max(0, v) / total) * circumference
    const visible = values.length > 1 ? Math.max(length - gap, Math.min(length, 1)) : length
    const segment = { length: visible, offset, share: Math.max(0, v) / total }
    offset += length
    return segment
  })
}

/** Indexes of the x labels to draw so that at most `maxLabels` fit; the last one is always kept. */
export function labelIndexes(count, maxLabels) {
  if (count <= maxLabels) return Array.from({ length: count }, (_, i) => i)
  const step = Math.ceil(count / maxLabels)
  const result = []
  for (let i = 0; i < count; i += step) result.push(i)
  if (result[result.length - 1] !== count - 1) {
    if (count - 1 - result[result.length - 1] < step / 2) result.pop()
    result.push(count - 1)
  }
  return result
}
