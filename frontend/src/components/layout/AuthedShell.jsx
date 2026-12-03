import { useEffect, useState } from 'react'
import { useAuth } from '../../auth/AuthContext.jsx'
import { ReferenceDataProvider } from '../../data/ReferenceDataContext.jsx'
import { PeriodProvider } from '../../data/PeriodContext.jsx'
import MonthPicker from './MonthPicker.jsx'
import { useTheme } from '../../theme/ThemeContext.jsx'
import QuickAddModal from '../transactions/QuickAddModal.jsx'
import Icon from '../ui/Icon.jsx'
import AppLayout from './AppLayout.jsx'

/** Layout for signed-in pages: shared data, quick-add modal, user menu, theme saved to the profile. */
export default function AuthedShell() {
  const { user, logout, updateSettings } = useAuth()
  const { theme } = useTheme()
  const [adding, setAdding] = useState(false)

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

  return (
    <ReferenceDataProvider>
      <PeriodProvider>
        <AppLayout onAdd={() => setAdding(true)} userMenu={userMenu} topbarExtra={<MonthPicker />} />
        {adding && <QuickAddModal onClose={() => setAdding(false)} />}
      </PeriodProvider>
    </ReferenceDataProvider>
  )
}
