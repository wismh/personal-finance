import { useState } from 'react'
import Modal from './Modal.jsx'

export default function ConfirmDialog({ title, message, confirmLabel = 'Видалити', danger = true, onConfirm, onClose, children }) {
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
