import { useState } from 'react'
import type { Category, CategoryType } from '../../api/types'
import { api, errorMessage } from '../../api/client'
import { useReferenceData } from '../../data/ReferenceDataContext'
import Icon from '../../components/ui/Icon'
import { SkeletonRows } from '../../components/ui/Skeleton'
import { useToast } from '../../components/ui/ToastContext'
import CategoryFormModal from './CategoryFormModal'
import DeleteCategoryDialog from './DeleteCategoryDialog'
import styles from './CategoriesPage.module.css'

const GROUPS: { type: CategoryType; title: string }[] = [
  { type: 'Expense', title: 'Витрати' },
  { type: 'Income', title: 'Доходи' },
]

export default function CategoriesPage() {
  const { categories, loaded, reloadCategories } = useReferenceData()
  const toast = useToast()
  const [form, setForm] = useState<{ category: Category | null; type?: CategoryType } | null>(null)
  const [deleting, setDeleting] = useState<Category | null>(null)
  const [showArchived, setShowArchived] = useState(false)

  async function saved() {
    toast.success(form?.category ? 'Категорію оновлено' : 'Категорію створено')
    setForm(null)
    await reloadCategories()
  }

  async function restore(category: Category) {
    try {
      await api.put(`/api/categories/${category.id}`, { name: category.name, icon: category.icon, color: category.color, isArchived: false })
      toast.success('Категорію відновлено')
      await reloadCategories()
    } catch (err) {
      toast.error(errorMessage(err))
    }
  }

  return (
    <section className="page">
      <div className="page-header">
        <h1>Категорії</h1>
        <div className="row">
          <label className="row" style={{ gap: 'var(--space-2)', fontSize: 'var(--font-size-sm)' }}>
            <input type="checkbox" checked={showArchived} onChange={(e) => setShowArchived(e.target.checked)} />
            Показати архівні
          </label>
          <button type="button" className="btn btn-primary" onClick={() => setForm({ category: null, type: 'Expense' })}>
            <Icon name="plus" size={18} /> Нова категорія
          </button>
        </div>
      </div>

      {!loaded ? (
        <div className="card"><SkeletonRows rows={8} /></div>
      ) : (
        <div className={styles.groups}>
          {GROUPS.map((g) => {
            const items = categories.filter((c) => c.type === g.type && (showArchived || !c.isArchived))
            return (
              <section key={g.type} className="card" aria-labelledby={`group-${g.type}`}>
                <div className={styles.groupHead}>
                  <h2 id={`group-${g.type}`}>{g.title}</h2>
                  <button type="button" className="btn btn-sm btn-ghost" onClick={() => setForm({ category: null, type: g.type })}>
                    <Icon name="plus" size={16} /> Додати
                  </button>
                </div>
                <ul className={styles.list}>
                  {items.map((c) => (
                    <li key={c.id} className={`${styles.item} ${c.isArchived ? styles.archived : ''}`}>
                      <span className={styles.icon} style={{ background: `${c.color}22`, color: c.color }} aria-hidden="true">{c.icon || c.name[0]}</span>
                      <span className={styles.name}>{c.name}</span>
                      {c.isArchived && <span className="badge">архів</span>}
                      <span className="spacer" />
                      {c.isArchived ? (
                        <button type="button" className="btn btn-sm btn-ghost" onClick={() => restore(c)}>Відновити</button>
                      ) : (
                        <>
                          <button type="button" className="icon-btn" onClick={() => setForm({ category: c })} aria-label={`Редагувати ${c.name}`}>
                            <Icon name="edit" size={16} />
                          </button>
                          <button type="button" className="icon-btn" onClick={() => setDeleting(c)} aria-label={`Видалити ${c.name}`}>
                            <Icon name="trash" size={16} />
                          </button>
                        </>
                      )}
                    </li>
                  ))}
                </ul>
              </section>
            )
          })}
        </div>
      )}

      {form && <CategoryFormModal category={form.category} defaultType={form.type} onSaved={saved} onClose={() => setForm(null)} />}
      {deleting && (
        <DeleteCategoryDialog
          category={deleting}
          categories={categories}
          onDone={async (message) => {
            toast.success(message)
            await reloadCategories()
          }}
          onError={toast.error}
          onClose={() => setDeleting(null)}
        />
      )}
    </section>
  )
}
