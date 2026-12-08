import { useState, type ChangeEvent, type FormEvent } from 'react'
import { Link } from 'react-router'
import { api, errorMessage } from '../../api/client'
import type { ExchangeRate, UserSettings } from '../../api/types'
import { useAuth, useUser } from '../../auth/AuthContext'
import type { IconName } from '../../components/ui/Icon'
import { useAsync } from '../../hooks/useAsync'
import Icon from '../../components/ui/Icon'
import { useToast } from '../../components/ui/ToastContext'
import { BASE_CURRENCIES } from '../../utils/currencies'
import { formatDate } from '../../utils/format'
import styles from './SettingsPage.module.css'

const TIME_ZONES = ['Europe/Kyiv', 'Europe/Warsaw', 'Europe/Berlin', 'Europe/London', 'America/New_York', 'UTC']
const DATE_FORMATS = [
  { value: 'dd.MM.yyyy', label: '31.12.2026' },
  { value: 'yyyy-MM-dd', label: '2026-12-31' },
  { value: 'MM/dd/yyyy', label: '12/31/2026' },
]

const links: { to: string; icon: IconName; label: string; text: string }[] = [
  { to: '/accounts', icon: 'wallet', label: 'Рахунки', text: 'Картки, готівка, депозити' },
  { to: '/categories', icon: 'tag', label: 'Категорії', text: 'Власні категорії доходів і витрат' },
  { to: '/recurring', icon: 'repeat', label: 'Регулярні платежі', text: 'Оренда, підписки, зарплата' },
]

export default function SettingsPage() {
  const { updateSettings, logout } = useAuth()
  const user = useUser()
  const toast = useToast()
  const [form, setForm] = useState<UserSettings>(user.settings)
  const [busy, setBusy] = useState(false)
  const rates = useAsync(() => api.get<ExchangeRate[]>('/api/exchange-rates'), [])
  const zones = TIME_ZONES.includes(form.timeZone) ? TIME_ZONES : [form.timeZone, ...TIME_ZONES]

  const set = (field: keyof UserSettings) => (e: ChangeEvent<HTMLSelectElement>) => setForm((f) => ({ ...f, [field]: e.target.value }))

  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    setBusy(true)
    try {
      await updateSettings(form)
      toast.success('Налаштування збережено')
    } catch (err) {
      toast.error(errorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="page">
      <h1>Налаштування</h1>

      <nav className={styles.links} aria-label="Керування даними">
        {links.map((l) => (
          <Link key={l.to} to={l.to} className={`card ${styles.link}`}>
            <span className={styles.linkIcon}><Icon name={l.icon} /></span>
            <span>
              <strong>{l.label}</strong>
              <span className="muted">{l.text}</span>
            </span>
            <Icon name="chevronRight" size={18} />
          </Link>
        ))}
      </nav>

      <div className={styles.columns}>
        <form className="card form-grid" onSubmit={submit} aria-labelledby="profile-title">
          <h2 id="profile-title">Профіль</h2>
          <p className="muted">{user.email}</p>
          <div className="field">
            <label htmlFor="s-currency">Базова валюта</label>
            <select id="s-currency" className="select" value={form.baseCurrency} onChange={set('baseCurrency')} aria-describedby="s-currency-help">
              {BASE_CURRENCIES.map((c) => <option key={c} value={c}>{c}</option>)}
            </select>
            <span id="s-currency-help" className="muted" style={{ fontSize: 'var(--font-size-xs)' }}>
              У ній показуються дашборд, аналітика і бюджети
            </span>
          </div>
          <div className="field">
            <label htmlFor="s-tz">Часовий пояс</label>
            <select id="s-tz" className="select" value={form.timeZone} onChange={set('timeZone')}>
              {zones.map((z) => <option key={z} value={z}>{z}</option>)}
            </select>
          </div>
          <div className="field">
            <label htmlFor="s-date">Формат дати</label>
            <select id="s-date" className="select" value={form.dateFormat} onChange={set('dateFormat')}>
              {DATE_FORMATS.map((f) => <option key={f.value} value={f.value}>{f.label}</option>)}
            </select>
          </div>
          <div className="field">
            <label htmlFor="s-theme">Тема</label>
            <select id="s-theme" className="select" value={form.theme} onChange={set('theme')}>
              <option value="light">Світла</option>
              <option value="dark">Темна</option>
            </select>
          </div>
          <div className="row">
            <button type="submit" className="btn btn-primary" disabled={busy}>Зберегти</button>
            <span className="spacer" />
            <button type="button" className="btn btn-ghost" onClick={logout}><Icon name="logout" size={16} /> Вийти</button>
          </div>
        </form>

        <section className="card" aria-labelledby="rates-title">
          <h2 id="rates-title">Курси НБУ</h2>
          <p className="muted" style={{ fontSize: 'var(--font-size-sm)', marginBottom: 'var(--space-3)' }}>
            Оновлюються автоматично. Для операцій береться курс на їхню дату.
          </p>
          {rates.data?.length === 0 && <p className="muted">Курсів ще немає.</p>}
          {rates.data && rates.data.length > 0 && (
            <table className="table">
              <thead><tr><th scope="col">Валюта</th><th scope="col" className="num">Гривень за 1</th><th scope="col">Дата</th></tr></thead>
              <tbody>
                {rates.data.map((r) => (
                  <tr key={r.currency}>
                    <td>{r.currency}</td>
                    <td className="num">{r.rate.toFixed(4).replace('.', ',')}</td>
                    <td className="muted">{formatDate(r.date, user.settings.dateFormat)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </section>
      </div>
    </section>
  )
}
