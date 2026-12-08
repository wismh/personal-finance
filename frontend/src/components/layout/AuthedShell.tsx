import { useEffect, useState } from 'react'
import { useAuth, useUser } from '../../auth/AuthContext'
import { ReferenceDataProvider } from '../../data/ReferenceDataContext'
import { PeriodProvider } from '../../data/PeriodContext'
import MonthPicker from './MonthPicker'
import { useTheme } from '../../theme/ThemeContext'
import QuickAddModal from '../transactions/QuickAddModal'
import Icon from '../ui/Icon'
import AppLayout from './AppLayout'

/** Layout for signed-in pages: shared data, quick-add modal, user menu, theme saved to the profile. */
export default function AuthedShell() {
  const { logout, updateSettings } = useAuth()
  const user = useUser()
  const { theme } = useTheme()
  const [adding, setAdding] = useState(false)

  useEffect(() => {
    if (theme !== user.settings.theme) {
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
