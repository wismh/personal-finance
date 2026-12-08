import { Navigate, Route, Routes } from 'react-router'
import AuthedShell from './components/layout/AuthedShell'
import LoginPage from './pages/auth/LoginPage'
import RegisterPage from './pages/auth/RegisterPage'
import TransactionsPage from './pages/transactions/TransactionsPage'
import AccountsPage from './pages/accounts/AccountsPage'
import CategoriesPage from './pages/categories/CategoriesPage'
import BudgetsPage from './pages/budgets/BudgetsPage'
import DashboardPage from './pages/dashboard/DashboardPage'
import SettingsPage from './pages/settings/SettingsPage'
import AnalyticsPage from './pages/analytics/AnalyticsPage'
import RecurringPage from './pages/recurring/RecurringPage'
import { PublicOnly, RequireAuth } from './auth/RouteGuards'

export default function App() {
  return (
    <Routes>
      <Route element={<PublicOnly />}>
        <Route path="login" element={<LoginPage />} />
        <Route path="register" element={<RegisterPage />} />
      </Route>
      <Route element={<RequireAuth />}>
        <Route element={<AuthedShell />}>
          <Route index element={<DashboardPage />} />
          <Route path="transactions" element={<TransactionsPage />} />
          <Route path="budgets" element={<BudgetsPage />} />
          <Route path="analytics" element={<AnalyticsPage />} />
          <Route path="accounts" element={<AccountsPage />} />
          <Route path="categories" element={<CategoriesPage />} />
          <Route path="recurring" element={<RecurringPage />} />
          <Route path="settings" element={<SettingsPage />} />
          <Route path="*" element={<Navigate to="/" replace />} />
        </Route>
      </Route>
    </Routes>
  )
}
