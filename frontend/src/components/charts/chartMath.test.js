import { donutSegments, labelIndexes, niceScale } from './chartMath.js'

describe('niceScale', () => {
  it('rounds up to a nice maximum with even ticks', () => {
    expect(niceScale(12_345)).toEqual({ max: 15_000, ticks: [0, 5_000, 10_000, 15_000] })
    expect(niceScale(100)).toEqual({ max: 100, ticks: [0, 25, 50, 75, 100] })
    expect(niceScale(0.7).max).toBeCloseTo(0.8)
  })

  it('handles empty data', () => {
    expect(niceScale(0)).toEqual({ max: 1, ticks: [0, 1] })
  })
})

describe('donutSegments', () => {
  it('splits the circle proportionally with consecutive offsets', () => {
    const segments = donutSegments([75, 25], 100, 0)
    expect(segments).toEqual([
      { length: 75, offset: 0, share: 0.75 },
      { length: 25, offset: 75, share: 0.25 },
    ])
  })

  it('keeps tiny segments visible and ignores negatives', () => {
    const [big, tiny] = donutSegments([1000, 0.1], 100)
    expect(tiny.length).toBeGreaterThan(0)
    expect(big.length).toBeCloseTo(97.99, 1)
    expect(donutSegments([0, -5], 100)).toEqual([])
  })
})

describe('labelIndexes', () => {
  it('keeps every label when they fit and thins them out otherwise', () => {
    expect(labelIndexes(3, 6)).toEqual([0, 1, 2])
    const thinned = labelIndexes(31, 8)
    expect(thinned.length).toBeLessThanOrEqual(9)
    expect(thinned[0]).toBe(0)
    expect(thinned.at(-1)).toBe(30)
  })
})
