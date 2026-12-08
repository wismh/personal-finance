import { useState, type ChangeEvent, type FormEvent } from 'react'
import { api, errorMessage } from '../../api/client'
import type { Category, CategoryType } from '../../api/types'
import Modal from '../../components/ui/Modal'

const COLORS: [string, ...string[]] = ['#16A34A', '#2563EB', '#DC2626', '#F59E0B', '#7C3AED', '#DB2777', '#0891B2', '#64748B']

interface CategoryFormModalProps {
  category: Category | null
  defaultType?: CategoryType
  onSaved: (category: Category) => void
  onClose: () => void
}

export default function CategoryFormModal({ category, defaultType = 'Expense', onSaved, onClose }: CategoryFormModalProps) {
  const [form, setForm] = useState<{ name: string; type: CategoryType; icon: string; color: string }>({
    name: category?.name ?? '',
    type: category?.type ?? defaultType,
    icon: category?.icon ?? '',
    color: category?.color ?? COLORS[0],
  })
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const set = (field: keyof typeof form) => (e: ChangeEvent<HTMLInputElement | HTMLSelectElement>) => setForm((f) => ({ ...f, [field]: e.target.value }))

  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    if (!form.name.trim()) {
      setError('Вкажіть назву категорії')
      return
    }
    setBusy(true)
    try {
      const body = { name: form.name.trim(), icon: form.icon.trim() || null, color: form.color.toUpperCase() }
      const saved = category
        ? await api.put<Category>(`/api/categories/${category.id}`, { ...body, isArchived: category.isArchived })
        : await api.post<Category>('/api/categories', { ...body, type: form.type })
      onSaved(saved)
    } catch (err) {
      setError(errorMessage(err))
      setBusy(false)
    }
  }

  return (
    <Modal
      title={category ? 'Редагувати категорію' : 'Нова категорія'}
      onClose={onClose}
      size="sm"
      footer={
        <>
          <button type="button" className="btn" onClick={onClose}>Скасувати</button>
          <button type="submit" form="category-form" className="btn btn-primary" disabled={busy}>Зберегти</button>
        </>
      }
    >
      <form id="category-form" className="form-grid" onSubmit={submit} noValidate>
        <div className="field">
          <label htmlFor="cat-name">Назва</label>
          <input id="cat-name" className="input" value={form.name} onChange={set('name')} maxLength={60} data-autofocus
            aria-invalid={error ? true : undefined} aria-describedby="cat-error" />
          {error && <span id="cat-error" className="field-error">{error}</span>}
        </div>
        {!category && (
          <div className="field">
            <label htmlFor="cat-type">Тип</label>
            <select id="cat-type" className="select" value={form.type} onChange={set('type')}>
              <option value="Expense">Витрата</option>
              <option value="Income">Дохід</option>
            </select>
          </div>
        )}
        <div className="field">
          <label htmlFor="cat-icon">Іконка (емодзі)</label>
          <input id="cat-icon" className="input" value={form.icon} onChange={set('icon')} maxLength={8} placeholder="🛒" />
        </div>
        <fieldset className="field" style={{ border: 'none', padding: 0, margin: 0 }}>
          <legend className="field-label">Колір</legend>
          <div className="row" style={{ flexWrap: 'wrap', gap: 'var(--space-2)' }}>
            {COLORS.map((c) => (
              <label key={c} title={c} style={{ cursor: 'pointer' }}>
                <input type="radio" name="cat-color" value={c} checked={form.color.toUpperCase() === c} onChange={set('color')} className="visually-hidden" />
                <span className="dot" style={{
                  width: 28, height: 28, background: c,
                  outline: form.color.toUpperCase() === c ? '3px solid var(--accent)' : 'none', outlineOffset: 2,
                }} />
                <span className="visually-hidden">{c}</span>
              </label>
            ))}
          </div>
        </fieldset>
      </form>
    </Modal>
  )
}
