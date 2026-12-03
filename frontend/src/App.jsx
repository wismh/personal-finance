import { Navigate, Route, Routes } from 'react-router'
import AuthedShell from './components/layout/AuthedShell.jsx'
import LoginPage from './pages/auth/LoginPage.jsx'
import RegisterPage from './pages/auth/RegisterPage.jsx'
import TransactionsPage from './pages/transactions/TransactionsPage.jsx'
import AccountsPage from './pages/accounts/AccountsPage.jsx'
import CategoriesPage from './pages/categories/CategoriesPage.jsx'
import BudgetsPage from './pages/budgets/BudgetsPage.jsx'
import DashboardPage from './pages/dashboard/DashboardPage.jsx'
import SettingsPage from './pages/settings/SettingsPage.jsx'
import AnalyticsPage from './pages/analytics/AnalyticsPage.jsx'
import RecurringPage from './pages/recurring/RecurringPage.jsx'
import { PublicOnly, RequireAuth } from './auth/RouteGuards.jsx'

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
