import { useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router'
import { useAuth } from '../../auth/AuthContext.jsx'
import Icon from '../../components/ui/Icon.jsx'
import styles from './AuthPage.module.css'

export default function LoginPage() {
  const { login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [form, setForm] = useState({ email: '', password: '' })
  const [error, setError] = useState(null)
  const [busy, setBusy] = useState(false)

  const update = (e) => setForm((f) => ({ ...f, [e.target.name]: e.target.value }))

  async function submit(e) {
    e.preventDefault()
    setBusy(true)
    setError(null)
    try {
      await login(form.email, form.password)
      navigate(location.state?.from ?? '/', { replace: true })
    } catch (err) {
      setError(err.message)
      setBusy(false)
    }
  }

  return (
    <main className={styles.wrap}>
      <form className={`card ${styles.card}`} onSubmit={submit} noValidate>
        <div className={styles.brand}>
          <span className={styles.brandMark}><Icon name="chart" size={18} /></span>
          Finance
        </div>
        <div>
          <h1>Вхід</h1>
          <p className="muted">Облік особистих фінансів і бюджетів</p>
        </div>
        <p className={styles.hint}>
          Демо-акаунт: <strong>demo@finance.local</strong> / <strong>Demo1234</strong>
        </p>
        {error && <div className={styles.alert} role="alert">{error}</div>}
        <div className="field">
          <label htmlFor="email">Email</label>
          <input id="email" name="email" type="email" className="input" autoComplete="email" required
            value={form.email} onChange={update} autoFocus />
        </div>
        <div className="field">
          <label htmlFor="password">Пароль</label>
          <input id="password" name="password" type="password" className="input" autoComplete="current-password" required
            value={form.password} onChange={update} />
        </div>
        <button type="submit" className={`btn btn-primary ${styles.submit}`} disabled={busy}>
          {busy ? 'Входимо…' : 'Увійти'}
        </button>
        <p className={styles.footer}>
          Немає акаунта? <Link to="/register">Зареєструватися</Link>
        </p>
      </form>
    </main>
  )
}
