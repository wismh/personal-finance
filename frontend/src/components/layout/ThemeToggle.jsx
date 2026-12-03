import { useTheme } from '../../theme/ThemeContext.jsx'
import Icon from '../ui/Icon.jsx'

export default function ThemeToggle() {
  const { theme, toggleTheme } = useTheme()
  const next = theme === 'dark' ? 'світлу' : 'темну'
  return (
    <button type="button" className="icon-btn" onClick={toggleTheme} aria-label={`Увімкнути ${next} тему`}>
      <Icon name={theme === 'dark' ? 'sun' : 'moon'} />
    </button>
  )
}
