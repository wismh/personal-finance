import type { ReactNode } from 'react'
import Icon, { type IconName } from './Icon'
import styles from './EmptyState.module.css'

interface EmptyStateProps {
  icon?: IconName
  title: string
  text?: ReactNode
  action?: ReactNode
}

export default function EmptyState({ icon = 'wallet', title, text, action }: EmptyStateProps) {
  return (
    <div className={`card ${styles.empty}`}>
      <span className={styles.icon}><Icon name={icon} size={28} /></span>
      <h2>{title}</h2>
      {text && <p className="muted">{text}</p>}
      {action}
    </div>
  )
}
