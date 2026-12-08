/** Rounds `value` up to a "nice" axis maximum (1, 2, 2.5, 5 × 10^n) and returns evenly spaced ticks from 0. */
export function niceScale(value: number, tickCount = 4): { max: number; ticks: number[] } {
  if (!(value > 0)) return { max: 1, ticks: [0, 1] }
  const rawStep = value / tickCount
  const magnitude = 10 ** Math.floor(Math.log10(rawStep))
  // 10 × magnitude is always >= rawStep, so a step is always found.
  const step = [1, 2, 2.5, 5, 10].map((m) => m * magnitude).find((s) => s >= rawStep) ?? 10 * magnitude
  const max = step * Math.ceil(value / step)
  const ticks: number[] = []
  for (let t = 0; t <= max + step / 2; t += step) ticks.push(Number(t.toFixed(10)))
  return { max, ticks }
}

/**
 * Donut segments as stroke-dasharray values on a circle of circumference `circumference`.
 * Each segment is shortened by `gap` so neighbours stay visually separate (tiny ones keep at least 1px).
 */
export interface DonutSegment {
  length: number
  offset: number
  share: number
}

export function donutSegments(values: number[], circumference: number, gap = 2): DonutSegment[] {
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
export function labelIndexes(count: number, maxLabels: number): number[] {
  if (count <= maxLabels) return Array.from({ length: count }, (_, i) => i)
  const step = Math.ceil(count / maxLabels)
  const result: number[] = []
  for (let i = 0; i < count; i += step) result.push(i)
  const lastShown = result.at(-1) ?? 0
  if (lastShown !== count - 1) {
    if (count - 1 - lastShown < step / 2) result.pop()
    result.push(count - 1)
  }
  return result
}
