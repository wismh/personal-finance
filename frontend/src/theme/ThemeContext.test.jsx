import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { ThemeProvider } from './ThemeContext.jsx'
import ThemeToggle from '../components/layout/ThemeToggle.jsx'

describe('theme', () => {
  it('toggles between light and dark and remembers the choice', async () => {
    localStorage.setItem('theme', 'light')
    render(<ThemeProvider><ThemeToggle /></ThemeProvider>)

    expect(document.documentElement.dataset.theme).toBe('light')
    await userEvent.click(screen.getByRole('button', { name: /темну тему/i }))

    expect(document.documentElement.dataset.theme).toBe('dark')
    expect(localStorage.getItem('theme')).toBe('dark')
    expect(screen.getByRole('button', { name: /світлу тему/i })).toBeInTheDocument()
  })
})
