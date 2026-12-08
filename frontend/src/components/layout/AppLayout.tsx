import type { ReactNode } from 'react'
import { NavLink, Link, Outlet } from 'react-router'
import Icon from '../ui/Icon'
import ThemeToggle from './ThemeToggle'
import { navItems } from './navItems'
import styles from './AppLayout.module.css'

const linkClass =
  (base: string | undefined) =>
  ({ isActive }: { isActive: boolean }) =>
    isActive ? `${base} ${styles.active}` : base

interface AppLayoutProps {
  onAdd?: () => void
  userMenu?: ReactNode
  topbarExtra?: ReactNode
}

export default function AppLayout({ onAdd, userMenu, topbarExtra }: AppLayoutProps) {
  return (
    <div className={styles.shell}>
      <aside className={styles.sidebar} aria-label="Головна навігація">
        <Link to="/" className={styles.brand}>
          <span className={styles.brandMark}><Icon name="chart" size={18} /></span>
          Finance
        </Link>
        <nav className={styles.nav}>
          {navItems.map((item) => (
            <NavLink key={item.to} to={item.to} end={item.end} className={linkClass(styles.navLink)}>
              <Icon name={item.icon} />
              {item.label}
            </NavLink>
          ))}
        </nav>
        {userMenu && <div className={styles.sidebarFooter}>{userMenu}</div>}
      </aside>

      <div className={styles.main}>
        <header className={styles.topbar}>
          <Link to="/" className={`${styles.brand} ${styles.mobileBrand}`} aria-label="Finance, на головну">
            <span className={styles.brandMark}><Icon name="chart" size={18} /></span>
          </Link>
          {topbarExtra}
          <span className="spacer" />
          <ThemeToggle />
          {onAdd && (
            <button type="button" className={`btn btn-primary ${styles.topAdd}`} onClick={onAdd}>
              <Icon name="plus" size={18} />
              <span className={styles.addLabel}>Додати транзакцію</span>
            </button>
          )}
        </header>

        <main className={styles.content} id="main">
          <Outlet />
        </main>
      </div>

      <nav className={styles.bottomNav} aria-label="Мобільна навігація">
        {navItems.filter((i) => i.mobile).map((item) => (
          <NavLink key={item.to} to={item.to} end={item.end} className={linkClass(styles.bottomLink)}>
            <Icon name={item.icon} size={22} />
            {item.label}
          </NavLink>
        ))}
        <NavLink to="/settings" className={linkClass(styles.bottomLink)}>
          <Icon name="more" size={22} />
          Ще
        </NavLink>
      </nav>

      {onAdd && (
        <button type="button" className={styles.fab} onClick={onAdd} aria-label="Додати транзакцію">
          <Icon name="plus" size={26} />
        </button>
      )}
    </div>
  )
}
