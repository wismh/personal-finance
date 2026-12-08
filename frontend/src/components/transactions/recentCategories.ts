const KEY = 'recentCategories'
const LIMIT = 6

export function getRecentCategoryIds(): string[] {
  try {
    const value: unknown = JSON.parse(localStorage.getItem(KEY) ?? '[]')
    return Array.isArray(value) ? value.filter((x): x is string => typeof x === 'string') : []
  } catch {
    return []
  }
}

export function rememberCategory(id: string | null | undefined): void {
  if (!id) return
  const next = [id, ...getRecentCategoryIds().filter((x) => x !== id)].slice(0, LIMIT)
  localStorage.setItem(KEY, JSON.stringify(next))
}
