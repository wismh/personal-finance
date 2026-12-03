import Icon from './Icon.jsx'
import styles from './EmptyState.module.css'

export default function EmptyState({ icon = 'wallet', title, text, action }) {
  return (
    <div className={`card ${styles.empty}`}>
      <span className={styles.icon}><Icon name={icon} size={28} /></span>
      <h2>{title}</h2>
      {text && <p className="muted">{text}</p>}
      {action}
    </div>
  )
}
