import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useState } from 'react'
import Modal from './Modal.jsx'

function Harness() {
  const [open, setOpen] = useState(false)
  return (
    <>
      <button type="button" onClick={() => setOpen(true)}>Відкрити</button>
      {open && (
        <Modal title="Діалог" onClose={() => setOpen(false)}>
          <input aria-label="Перше" data-autofocus />
          <button type="button">Останнє</button>
        </Modal>
      )}
    </>
  )
}

describe('Modal', () => {
  it('focuses the marked field, traps Tab, closes on Esc and restores focus', async () => {
    const user = userEvent.setup()
    render(<Harness />)
    const opener = screen.getByRole('button', { name: 'Відкрити' })

    await user.click(opener)
    expect(screen.getByRole('dialog', { name: 'Діалог' })).toBeInTheDocument()
    expect(screen.getByLabelText('Перше')).toHaveFocus()

    await user.tab()
    await user.tab()
    await user.tab()
    expect(screen.getByLabelText('Перше')).toHaveFocus()

    await user.keyboard('{Escape}')
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    expect(opener).toHaveFocus()
  })
})
