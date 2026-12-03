import { useState } from 'react'
import { api } from '../../api/client.js'
import ConfirmDialog from '../../components/ui/ConfirmDialog.jsx'

const outcomeMessages = {
  Deleted: 'Категорію видалено',
  Archived: 'Категорія має операції, тому її заархівовано: в історії й аналітиці вона залишиться',
  Moved: 'Операції перенесено, категорію видалено',
}

export default function DeleteCategoryDialog({ category, categories, onDone, onError, onClose }) {
  const [moveTo, setMoveTo] = useState('')
  const targets = categories.filter((c) => c.type === category.type && c.id !== category.id && !c.isArchived)

  async function confirm() {
    try {
      const result = await api.delete(`/api/categories/${category.id}${moveTo ? `?moveTo=${moveTo}` : ''}`)
      onDone(outcomeMessages[result.outcome])
    } catch (err) {
      onError(err.message)
      throw err
    }
  }

  return (
    <ConfirmDialog title={`Видалити «${category.name}»?`} onConfirm={confirm} onClose={onClose}>
      <p>Якщо в категорії немає операцій, її буде видалено. Якщо є, вона перейде в архів, або операції можна перенести в іншу категорію.</p>
      <div className="field">
        <label htmlFor="move-to">Перенести операції в</label>
        <select id="move-to" className="select" value={moveTo} onChange={(e) => setMoveTo(e.target.value)}>
          <option value="">Не переносити (архівувати, якщо є операції)</option>
          {targets.map((c) => <option key={c.id} value={c.id}>{c.icon} {c.name}</option>)}
        </select>
      </div>
      <p className="muted" style={{ fontSize: 'var(--font-size-sm)' }}>Бюджет на цю категорію буде закрито.</p>
    </ConfirmDialog>
  )
}
