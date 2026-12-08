import { useState, type ReactNode } from 'react'
import Modal from './Modal'

interface ConfirmDialogProps {
  title: string
  message?: ReactNode
  confirmLabel?: string
  danger?: boolean
  onConfirm: () => Promise<unknown> | void
  onClose: () => void
  children?: ReactNode
}

export default function ConfirmDialog({
  title,
  message,
  confirmLabel = 'Видалити',
  danger = true,
  onConfirm,
  onClose,
  children,
}: ConfirmDialogProps) {
  const [busy, setBusy] = useState(false)

  async function confirm() {
    setBusy(true)
    try {
      await onConfirm()
      onClose()
    } catch {
      setBusy(false)
    }
  }

  return (
    <Modal
      title={title}
      onClose={onClose}
      size="sm"
      footer={
        <>
          <button type="button" className="btn" onClick={onClose} data-autofocus>Скасувати</button>
          <button type="button" className={`btn ${danger ? 'btn-danger' : 'btn-primary'}`} onClick={confirm} disabled={busy}>
            {confirmLabel}
          </button>
        </>
      }
    >
      <div className="form-grid">
        {message && <p>{message}</p>}
        {children}
      </div>
    </Modal>
  )
}
