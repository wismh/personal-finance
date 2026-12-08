import { useState, type ChangeEvent, type FormEvent } from 'react'
import { errorMessage, validationErrors } from '../../api/client'
import { Link, useNavigate } from 'react-router'
import { useAuth } from '../../auth/AuthContext'
import Icon from '../../components/ui/Icon'
import { BASE_CURRENCIES } from '../../utils/currencies'
import styles from './AuthPage.module.css'

function browserTimeZone() {
  try {
    return Intl.DateTimeFormat().resolvedOptions().timeZone
  } catch {
    return undefined
  }
}

export default function RegisterPage() {
  const { register } = useAuth()
  const navigate = useNavigate()
  const [form, setForm] = useState({ email: '', password: '', baseCurrency: 'UAH' })
  const [errors, setErrors] = useState<Record<string, string[]>>({})
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const update = (e: ChangeEvent<HTMLInputElement | HTMLSelectElement>) => setForm((f) => ({ ...f, [e.target.name]: e.target.value }))

  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    setBusy(true)
    setError(null)
    setErrors({})
    try {
      await register({ ...form, timeZone: browserTimeZone() })
      navigate('/', { replace: true })
    } catch (err) {
      const fields = validationErrors(err)
      if (Object.keys(fields).length) setErrors(fields)
      else setError(errorMessage(err))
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
          <h1>Реєстрація</h1>
          <p className="muted">Кілька секунд, і можна починати облік</p>
        </div>
        {error && <div className={styles.alert} role="alert">{error}</div>}
        <div className="field">
          <label htmlFor="email">Email</label>
          <input id="email" name="email" type="email" className="input" autoComplete="email" required autoFocus
            value={form.email} onChange={update} aria-invalid={!!errors.email} aria-describedby="email-error" />
          {errors.email?.[0] && <span id="email-error" className="field-error">{errors.email[0]}</span>}
        </div>
        <div className="field">
          <label htmlFor="password">Пароль</label>
          <input id="password" name="password" type="password" className="input" autoComplete="new-password" required
            value={form.password} onChange={update} aria-invalid={!!errors.password} aria-describedby="password-help" />
          <span id="password-help" className={errors.password ? 'field-error' : 'muted'} style={{ fontSize: 'var(--font-size-xs)' }}>
            {errors.password?.[0] ?? 'Щонайменше 8 символів, літера й цифра'}
          </span>
        </div>
        <div className="field">
          <label htmlFor="baseCurrency">Базова валюта</label>
          <select id="baseCurrency" name="baseCurrency" className="select" value={form.baseCurrency} onChange={update}>
            {BASE_CURRENCIES.map((c) => <option key={c} value={c}>{c}</option>)}
          </select>
        </div>
        <button type="submit" className={`btn btn-primary ${styles.submit}`} disabled={busy}>
          {busy ? 'Створюємо…' : 'Створити акаунт'}
        </button>
        <p className={styles.footer}>
          Вже є акаунт? <Link to="/login">Увійти</Link>
        </p>
      </form>
    </main>
  )
}
