import styles from './Skeleton.module.css'

interface SkeletonProps {
  width?: number | string
  height?: number | string
  radius?: number | string
  className?: string
}

export function Skeleton({ width = '100%', height = 16, radius, className = '' }: SkeletonProps) {
  return <span className={`${styles.skeleton} ${className}`} style={{ width, height, borderRadius: radius }} aria-hidden="true" />
}

export function SkeletonCard({ lines = 3 }: { lines?: number }) {
  return (
    <div className="card" aria-hidden="true">
      <div className={styles.stack}>
        <Skeleton width="40%" height={14} />
        <Skeleton width="60%" height={28} />
        {Array.from({ length: lines - 2 }, (_, i) => <Skeleton key={i} height={12} />)}
      </div>
    </div>
  )
}

export function SkeletonRows({ rows = 6 }: { rows?: number }) {
  return (
    <div className={styles.stack} role="status" aria-label="Завантаження">
      {Array.from({ length: rows }, (_, i) => <Skeleton key={i} height={44} radius={8} />)}
    </div>
  )
}
