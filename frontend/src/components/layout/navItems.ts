import type { IconName } from '../ui/Icon'

export interface NavItem {
  to: string
  label: string
  icon: IconName
  /** Match only the exact path (for "/"). */
  end?: boolean
  /** Shown in the mobile bottom bar. */
  mobile?: boolean
}

export const navItems: NavItem[] = [
  { to: '/', label: 'Огляд', icon: 'dashboard', end: true, mobile: true },
  { to: '/transactions', label: 'Операції', icon: 'list', mobile: true },
  { to: '/budgets', label: 'Бюджети', icon: 'budget', mobile: true },
  { to: '/analytics', label: 'Аналітика', icon: 'chart', mobile: true },
  { to: '/accounts', label: 'Рахунки', icon: 'wallet' },
  { to: '/categories', label: 'Категорії', icon: 'tag' },
  { to: '/recurring', label: 'Регулярні', icon: 'repeat' },
  { to: '/settings', label: 'Налаштування', icon: 'settings' },
]
