import { Link } from 'react-router'
import { api, toQuery } from '../../api/client.js'
import { useAsync } from '../../hooks/useAsync.js'
import TrendChart from '../../components/charts/TrendChart.jsx'
import { Skeleton } from '../../components/ui/Skeleton.jsx'
import { resolvePeriod, toChartPoints } from '../analytics/analyticsPeriods.js'
import styles from './DashboardPage.module.css'

/** Mini chart: income vs expense for the six months ending with the selected one. */
export default function DashboardTrend({ month, version, currency }) {
  const { from, to } = resolvePeriod('6m', month)
  const { data } = useAsync(() => api.get(`/api/analytics/timeseries${toQuery({ from, to, granularity: 'Month' })}`), [from, to, version])

  return (
    <section className="card" aria-labelledby="trend-title">
      <div className={styles.sectionHead}>
        <h2 id="trend-title">Доходи та витрати за пів року</h2>
        <Link to="/analytics">Аналітика</Link>
      </div>
      {!data ? <Skeleton height={180} /> : (
        <TrendChart points={toChartPoints(data.points, 'Month')} currency={currency ?? data.baseCurrency} height={180} title="Доходи та витрати за пів року" />
      )}
    </section>
  )
}
