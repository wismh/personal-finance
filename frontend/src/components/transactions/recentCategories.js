const KEY = 'recentCategories'
const LIMIT = 6

export function getRecentCategoryIds() {
  try {
    const value = JSON.parse(localStorage.getItem(KEY) ?? '[]')
    return Array.isArray(value) ? value : []
  } catch {
    return []
  }
}

export function rememberCategory(id) {
  if (!id) return
  const next = [id, ...getRecentCategoryIds().filter((x) => x !== id)].slice(0, LIMIT)
  localStorage.setItem(KEY, JSON.stringify(next))
}
