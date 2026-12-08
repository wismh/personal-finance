import { useTheme } from '../../theme/ThemeContext'
import Icon from '../ui/Icon'

export default function ThemeToggle() {
  const { theme, toggleTheme } = useTheme()
  const next = theme === 'dark' ? 'світлу' : 'темну'
  return (
    <button type="button" className="icon-btn" onClick={toggleTheme} aria-label={`Увімкнути ${next} тему`}>
      <Icon name={theme === 'dark' ? 'sun' : 'moon'} />
    </button>
  )
}
