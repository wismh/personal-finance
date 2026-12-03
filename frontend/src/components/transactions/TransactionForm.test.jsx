import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi } from 'vitest'
import { ApiError } from '../../api/client.js'
import TransactionForm from './TransactionForm.jsx'

const accounts = [
  { id: 'uah', name: 'Картка', currency: 'UAH', isArchived: false },
  { id: 'uah2', name: 'Готівка', currency: 'UAH', isArchived: false },
  { id: 'usd', name: 'Долари', currency: 'USD', isArchived: false },
  { id: 'old', name: 'Старий', currency: 'UAH', isArchived: true },
]
const categories = [
  { id: 'food', name: 'Продукти', type: 'Expense', icon: '🛒', isArchived: false },
  { id: 'salary', name: 'Зарплата', type: 'Income', icon: '💼', isArchived: false },
  { id: 'gone', name: 'Стара', type: 'Expense', icon: '', isArchived: true },
]

function renderForm(props = {}) {
  const onSubmit = props.onSubmit ?? vi.fn().mockResolvedValue()
  render(
    <>
      <TransactionForm id="tf" accounts={accounts} categories={categories} onSubmit={onSubmit} {...props} />
      <button type="submit" form="tf">Зберегти</button>
    </>,
  )
  return { onSubmit, user: userEvent.setup() }
}

describe('TransactionForm', () => {
  it('marks the amount field for initial focus and defaults to an expense dated today', () => {
    renderForm()

    expect(screen.getByLabelText(/^Сума/)).toHaveAttribute('data-autofocus')
    expect(screen.getByRole('radio', { name: 'Витрата' })).toBeChecked()
    expect(screen.getByLabelText('Дата').value).toMatch(/^\d{4}-\d{2}-\d{2}$/)
  })

  it('shows only categories of the selected type and hides archived ones', async () => {
    const { user } = renderForm()
    const category = () => screen.getByLabelText('Категорія')

    expect(category()).toHaveTextContent('Продукти')
    expect(category()).not.toHaveTextContent('Зарплата')
    expect(category()).not.toHaveTextContent('Стара')

    await user.click(screen.getByRole('radio', { name: 'Дохід' }))
    expect(category()).toHaveTextContent('Зарплата')
    expect(category()).not.toHaveTextContent('Продукти')
  })

  it('switches to transfer: no category, a destination account, and no archived accounts', async () => {
    const { user } = renderForm()

    await user.click(screen.getByRole('radio', { name: 'Переказ' }))

    expect(screen.queryByLabelText('Категорія')).not.toBeInTheDocument()
    expect(screen.getByLabelText('На рахунок')).toBeInTheDocument()
    expect(screen.getByLabelText('З рахунку')).not.toHaveTextContent('Старий')
  })

  it('asks for the received amount only for a transfer between currencies', async () => {
    const { user, onSubmit } = renderForm()
    await user.click(screen.getByRole('radio', { name: 'Переказ' }))
    await user.selectOptions(screen.getByLabelText('На рахунок'), 'uah2')
    expect(screen.queryByLabelText(/Сума зарахування/)).not.toBeInTheDocument()

    await user.selectOptions(screen.getByLabelText('На рахунок'), 'usd')
    expect(screen.getByLabelText('Сума зарахування (USD)')).toBeInTheDocument()

    await user.type(screen.getByLabelText(/^Сума \(UAH\)/), '4150')
    await user.click(screen.getByRole('button', { name: 'Зберегти' }))
    expect(screen.getByText('Вкажіть суму зарахування')).toBeInTheDocument()
    expect(onSubmit).not.toHaveBeenCalled()

    await user.type(screen.getByLabelText('Сума зарахування (USD)'), '100,50')
    await user.click(screen.getByRole('button', { name: 'Зберегти' }))
    expect(onSubmit).toHaveBeenCalledWith(expect.objectContaining({
      type: 'Transfer', accountId: 'uah', toAccountId: 'usd', amount: 4150, toAmount: 100.5, categoryId: null,
    }))
  })

  it('validates amount, category and distinct accounts before sending', async () => {
    const { user, onSubmit } = renderForm()

    await user.type(screen.getByLabelText(/^Сума/), '0')
    await user.click(screen.getByRole('button', { name: 'Зберегти' }))
    expect(screen.getByText('Сума має бути більшою за нуль')).toBeInTheDocument()
    expect(screen.getByLabelText('Категорія')).toHaveAccessibleDescription('Оберіть категорію')

    await user.click(screen.getByRole('radio', { name: 'Переказ' }))
    await user.selectOptions(screen.getByLabelText('На рахунок'), 'uah')
    await user.click(screen.getByRole('button', { name: 'Зберегти' }))
    expect(screen.getByText('Оберіть різні рахунки для переказу')).toBeInTheDocument()
    expect(onSubmit).not.toHaveBeenCalled()
  })

  it('sends a parsed expense with decimal comma', async () => {
    const { user, onSubmit } = renderForm()

    await user.type(screen.getByLabelText(/^Сума/), '1 234,56')
    await user.selectOptions(screen.getByLabelText('Категорія'), 'food')
    await user.type(screen.getByLabelText('Опис'), ' Сільпо ')
    await user.click(screen.getByRole('button', { name: 'Зберегти' }))

    expect(onSubmit).toHaveBeenCalledWith(expect.objectContaining({
      type: 'Expense', accountId: 'uah', categoryId: 'food', amount: 1234.56, toAccountId: null, toAmount: null, description: 'Сільпо',
    }))
  })

  it('shows field errors returned by the API', async () => {
    const onSubmit = vi.fn().mockRejectedValue(new ApiError({ status: 400, errors: { categoryId: ['Категорія не відповідає типу операції'] } }))
    const { user } = renderForm({ onSubmit })

    await user.type(screen.getByLabelText(/^Сума/), '10')
    await user.selectOptions(screen.getByLabelText('Категорія'), 'food')
    await user.click(screen.getByRole('button', { name: 'Зберегти' }))

    expect(await screen.findByText('Категорія не відповідає типу операції')).toBeInTheDocument()
    expect(screen.getByLabelText('Категорія')).toHaveAttribute('aria-invalid', 'true')
  })
})
