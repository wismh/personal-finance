import { addMonths, monthRange } from './dates'
import { formatDate, formatMoney, formatMonth, formatPercent, parseAmount, plural } from './format'

// Intl uses narrow no-break spaces as group separators; compare with plain spaces.
const plain = (s: string) => s.replace(new RegExp(`[${String.fromCharCode(0xa0, 0x202f)}]`, 'g'), ' ')

describe('formatMoney', () => {
  it('formats hryvnias with grouping and two decimals', () => {
    expect(plain(formatMoney(1234.5, 'UAH'))).toBe('1 234,50 ₴')
  })

  it('uses a real minus sign and optional plus sign', () => {
    expect(plain(formatMoney(-12, 'UAH'))).toBe('−12,00 ₴')
    expect(plain(formatMoney(12, 'UAH', { sign: true }))).toBe('+12,00 ₴')
    expect(plain(formatMoney(0, 'UAH', { sign: true }))).toBe('0,00 ₴')
  })

  it('formats other currencies', () => {
    expect(plain(formatMoney(100, 'USD'))).toMatch(/^100,00\s(USD|\$)$/)
    expect(plain(formatMoney(2500, 'EUR'))).toMatch(/^2 500,00\s(EUR|€)$/)
  })
})

describe('formatDate', () => {
  it('formats ISO dates in every supported format without time zone shifts', () => {
    expect(formatDate('2026-03-05')).toBe('05.03.2026')
    expect(formatDate('2026-03-05', 'yyyy-MM-dd')).toBe('2026-03-05')
    expect(formatDate('2026-03-05', 'MM/dd/yyyy')).toBe('03/05/2026')
    expect(formatDate('2026-12-31T23:59:59Z')).toBe('31.12.2026')
    expect(formatDate(null)).toBe('')
  })

  it('names months in Ukrainian', () => {
    expect(formatMonth('2026-02')).toBe('Лютий 2026')
  })
})

describe('parseAmount', () => {
  it('accepts decimal comma, dot and spaces', () => {
    expect(parseAmount('1 234,56')).toBe(1234.56)
    expect(parseAmount('1234.5')).toBe(1234.5)
    expect(parseAmount(String.fromCharCode(0xa0) + '100')).toBe(100)
  })

  it('rejects text', () => {
    expect(parseAmount('abc')).toBeNaN()
    expect(parseAmount('')).toBeNaN()
    expect(parseAmount('1,2,3')).toBeNaN()
  })
})

describe('dates', () => {
  it('computes month ranges including leap February', () => {
    expect(monthRange('2028-02')).toEqual({ from: '2028-02-01', to: '2028-02-29' })
    expect(monthRange('2026-02')).toEqual({ from: '2026-02-01', to: '2026-02-28' })
  })

  it('adds months across years', () => {
    expect(addMonths('2026-01', -1)).toBe('2025-12')
    expect(addMonths('2026-12', 1)).toBe('2027-01')
  })

  it('formats percentages with a comma', () => {
    expect(formatPercent(83.333, 1)).toBe('83,3%')
  })
})

describe('plural', () => {
  it('picks the Ukrainian form', () => {
    const forms = ['операція', 'операції', 'операцій'] as const
    expect([1, 2, 5, 11, 12, 21, 22, 25, 101].map((n) => plural(n, forms))).toEqual([
      'операція', 'операції', 'операцій', 'операцій', 'операцій', 'операція', 'операції', 'операцій', 'операція',
    ])
  })
})
