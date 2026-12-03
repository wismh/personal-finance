import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi } from 'vitest'
import RecurringFormModal from './RecurringFormModal.jsx'

const post = vi.fn()
vi.mock('../../api/client.js', () => ({ api: { post: (...args) => post(...args), put: vi.fn() } }))

const accounts = [{ id: 'acc', name: 'Картка', currency: 'UAH' }]
const categories = [
  { id: 'subs', name: 'Підписки', type: 'Expense', icon: '🔁', isArchived: false },
  { id: 'salary', name: 'Зарплата', type: 'Income', icon: '💼', isArchived: false },
]

describe('RecurringFormModal', () => {
  it('validates the amount and creates a monthly template', async () => {
    const onSaved = vi.fn()
    post.mockResolvedValueOnce({ id: 't1', nextRunDate: '2026-04-01' })
    const user = userEvent.setup()
    render(<RecurringFormModal accounts={accounts} categories={categories} onSaved={onSaved} onClose={() => {}} />)

    await user.click(screen.getByRole('button', { name: 'Зберегти' }))
    expect(screen.getByText('Сума має бути більшою за нуль')).toBeInTheDocument()
    expect(post).not.toHaveBeenCalled()

    await user.type(screen.getByLabelText('Сума'), '199,50')
    await user.type(screen.getByLabelText('Опис'), 'Netflix')
    await user.clear(screen.getByLabelText('Перший платіж'))
    await user.type(screen.getByLabelText('Перший платіж'), '2026-01-31')
    expect(screen.getByText(/останній день місяця/)).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Зберегти' }))

    expect(post).toHaveBeenCalledWith('/api/recurring', {
      type: 'Expense', accountId: 'acc', categoryId: 'subs', amount: 199.5, description: 'Netflix', frequency: 'Monthly', startDate: '2026-01-31',
    })
    expect(onSaved).toHaveBeenCalled()
  })

  it('offers income categories for an income template', async () => {
    const user = userEvent.setup()
    render(<RecurringFormModal accounts={accounts} categories={categories} onSaved={() => {}} onClose={() => {}} />)

    await user.click(screen.getByRole('radio', { name: 'Дохід' }))

    expect(screen.getByLabelText('Категорія')).toHaveDisplayValue('💼 Зарплата')
  })
})
