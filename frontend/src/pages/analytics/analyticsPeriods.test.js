import { resolvePeriod, toChartPoints } from './analyticsPeriods.js'

describe('resolvePeriod', () => {
  it('uses days for one month and months for longer periods', () => {
    expect(resolvePeriod('month', '2026-02')).toEqual({ from: '2026-02-01', to: '2026-02-28', granularity: 'Day' })
    expect(resolvePeriod('3m', '2026-02')).toEqual({ from: '2025-12-01', to: '2026-02-28', granularity: 'Month' })
    expect(resolvePeriod('12m', '2026-12')).toEqual({ from: '2026-01-01', to: '2026-12-31', granularity: 'Month' })
  })
})

describe('toChartPoints', () => {
  it('labels days and months in Ukrainian', () => {
    expect(toChartPoints([{ period: '2026-03-05', income: 1, expense: 2 }], 'Day')[0]).toEqual({ label: '5', fullLabel: '5 бер', income: 1, expense: 2 })
    expect(toChartPoints([{ period: '2026-03-01', income: 0, expense: 0 }], 'Month')[0]).toMatchObject({ label: 'бер 26', fullLabel: 'Березень 2026' })
  })
})
