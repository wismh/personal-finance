import { useEffect, useState, type ChangeEvent, type FormEvent } from 'react'
import { Link, useLocation, useNavigate } from 'react-router'
import { api, errorMessage } from '../../api/client'
import type { DemoInfo } from '../../api/types'
import { useAuth } from '../../auth/AuthContext'
import Icon from '../../components/ui/Icon'
import styles from './AuthPage.module.css'

export default function LoginPage() {
  const { login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [form, setForm] = useState({ email: '', password: '' })
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const [demo, setDemo] = useState<DemoInfo | null>(null)

  // The server tells whether it has a demo account (404 when seeding is off).
  useEffect(() => {
    let active = true
    api.get<DemoInfo>('/api/demo', { auth: false }).then((d) => active && setDemo(d), () => {})
    return () => {
      active = false
    }
  }, [])

  const update = (e: ChangeEvent<HTMLInputElement>) => setForm((f) => ({ ...f, [e.target.name]: e.target.value }))

  async function signIn(email: string, password: string) {
    setBusy(true)
    setError(null)
    try {
      await login(email, password)
      const from = (location.state as { from?: string } | null)?.from
      navigate(from ?? '/', { replace: true })
    } catch (err) {
      setError(errorMessage(err))
      setBusy(false)
    }
  }

  function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    signIn(form.email, form.password)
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
        {demo && (
          <div className={styles.hint}>
            <p>Демо-акаунт: <strong>{demo.email}</strong> / <strong>{demo.password}</strong></p>
            <button type="button" className="btn btn-sm" onClick={() => signIn(demo.email, demo.password)} disabled={busy}>
              Увійти в демо
            </button>
          </div>
        )}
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
