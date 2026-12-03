import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router'
import { vi } from 'vitest'
import { ApiError } from '../../api/client.js'
import LoginPage from './LoginPage.jsx'

const login = vi.fn()
vi.mock('../../auth/AuthContext.jsx', () => ({ useAuth: () => ({ login }) }))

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
  beforeEach(() => login.mockReset())

  it('signs in and goes to the dashboard', async () => {
    login.mockResolvedValueOnce()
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
})
