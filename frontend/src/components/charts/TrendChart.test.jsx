import { render, screen, within } from '@testing-library/react'
import DonutChart from './DonutChart.jsx'
import TrendChart from './TrendChart.jsx'

describe('charts', () => {
  it('repeats the trend numbers in an accessible table', () => {
    render(<TrendChart points={[{ label: 'бер 26', fullLabel: 'Березень 2026', income: 1000, expense: 250 }]} currency="UAH" title="Тренд" />)

    const table = screen.getByRole('table', { name: 'Тренд' })
    expect(within(table).getByRole('rowheader', { name: 'Березень 2026' })).toBeInTheDocument()
    expect(within(table).getAllByRole('cell')).toHaveLength(2)
  })

  it('labels the donut for screen readers', () => {
    render(<DonutChart items={[{ id: 'a', label: 'Продукти', value: 3, color: '#000' }, { id: 'b', label: 'Кафе', value: 1, color: '#111' }]} label="Структура витрат" />)

    expect(screen.getByRole('img', { name: 'Структура витрат' })).toBeInTheDocument()
  })
})
