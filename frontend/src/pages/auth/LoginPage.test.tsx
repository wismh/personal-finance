import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router'
import { vi } from 'vitest'
import { ApiError } from '../../api/client'
import LoginPage from './LoginPage'

const login = vi.fn()
const get = vi.fn()
vi.mock('../../auth/AuthContext', () => ({ useAuth: () => ({ login }) }))
vi.mock('../../api/client', async (importOriginal) => ({ ...(await importOriginal<object>()), api: { get: (...args: unknown[]) => get(...args) } }))

function renderPage() {
  render(
    <MemoryRouter initialEntries={['/login']}>
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/" element={<p>Головна</p>} />
      </Routes>
    </MemoryRouter>,
  )
}

describe('LoginPage', () => {
  beforeEach(() => {
    login.mockReset()
    get.mockReset().mockRejectedValue(new ApiError({ status: 404 }))
  })

  it('signs in and goes to the dashboard', async () => {
    login.mockResolvedValueOnce(undefined)
    renderPage()

    await userEvent.type(screen.getByLabelText('Email'), 'a@example.com')
    await userEvent.type(screen.getByLabelText('Пароль'), 'Passw0rd')
    await userEvent.click(screen.getByRole('button', { name: 'Увійти' }))

    expect(login).toHaveBeenCalledWith('a@example.com', 'Passw0rd')
    expect(await screen.findByText('Головна')).toBeInTheDocument()
  })

  it('shows the server error message', async () => {
    login.mockRejectedValueOnce(new ApiError({ status: 401, detail: 'Невірний email або пароль' }))
    renderPage()

    await userEvent.type(screen.getByLabelText('Email'), 'a@example.com')
    await userEvent.type(screen.getByLabelText('Пароль'), 'bad')
    await userEvent.click(screen.getByRole('button', { name: 'Увійти' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Невірний email або пароль')
  })

  it('offers a one-click demo login when the server has a demo account', async () => {
    get.mockResolvedValueOnce({ email: 'demo@finance.local', password: 'Demo1234' })
    login.mockResolvedValueOnce(undefined)
    renderPage()

    await userEvent.click(await screen.findByRole('button', { name: 'Увійти в демо' }))

    expect(get).toHaveBeenCalledWith('/api/demo', { auth: false })
    expect(login).toHaveBeenCalledWith('demo@finance.local', 'Demo1234')
  })

  it('hides the demo hint when the server has none', async () => {
    renderPage()
    await screen.findByRole('button', { name: 'Увійти' })
    expect(screen.queryByText(/Демо-акаунт/)).not.toBeInTheDocument()
  })
})
