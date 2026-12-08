import { useState } from 'react'
import { api, errorMessage } from '../../api/client'
import type { Category, CategoryDeleteOutcome, DeleteCategoryResult } from '../../api/types'
import ConfirmDialog from '../../components/ui/ConfirmDialog'

const outcomeMessages: Record<CategoryDeleteOutcome, string> = {
  Deleted: 'Категорію видалено',
  Archived: 'Категорія має операції, тому її заархівовано: в історії й аналітиці вона залишиться',
  Moved: 'Операції перенесено, категорію видалено',
}

interface DeleteCategoryDialogProps {
  category: Category
  categories: Category[]
  onDone: (message: string) => Promise<void> | void
  onError: (message: string) => void
  onClose: () => void
}

export default function DeleteCategoryDialog({ category, categories, onDone, onError, onClose }: DeleteCategoryDialogProps) {
  const [moveTo, setMoveTo] = useState('')
  const targets = categories.filter((c) => c.type === category.type && c.id !== category.id && !c.isArchived)

  async function confirm() {
    try {
      const result = await api.delete<DeleteCategoryResult>(`/api/categories/${category.id}${moveTo ? `?moveTo=${moveTo}` : ''}`)
      await onDone(outcomeMessages[result.outcome])
    } catch (err) {
      onError(errorMessage(err))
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
