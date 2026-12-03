import { useEffect } from 'react'
import { useAuth } from '../../auth/AuthContext.jsx'
import { useTheme } from '../../theme/ThemeContext.jsx'
import Icon from '../ui/Icon.jsx'
import AppLayout from './AppLayout.jsx'

/** Layout for signed-in pages: user menu, and theme changes saved to the profile. */
export default function AuthedShell({ onAdd, topbarExtra }) {
  const { user, logout, updateSettings } = useAuth()
  const { theme } = useTheme()

  useEffect(() => {
    if (user && theme !== user.settings.theme) {
      updateSettings({ ...user.settings, theme }).catch(() => {})
    }
  }, [theme, user, updateSettings])

  const userMenu = (
    <>
      <span title={user.email}>{user.email}</span>
      <button type="button" className="btn btn-ghost btn-sm" onClick={logout} style={{ justifyContent: 'flex-start', padding: 0 }}>
        <Icon name="logout" size={16} /> Вийти
      </button>
    </>
  )

  return <AppLayout onAdd={onAdd} userMenu={userMenu} topbarExtra={topbarExtra} />
}
