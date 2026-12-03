export default function FullPageLoader() {
  return (
    <div style={{ minHeight: '100vh', display: 'grid', placeItems: 'center' }} role="status" aria-live="polite">
      <span className="muted">Завантаження…</span>
    </div>
  )
}
