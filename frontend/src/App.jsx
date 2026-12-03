import { Navigate, Route, Routes } from 'react-router'
import AuthedShell from './components/layout/AuthedShell.jsx'
import PlaceholderPage from './pages/PlaceholderPage.jsx'
import LoginPage from './pages/auth/LoginPage.jsx'
import RegisterPage from './pages/auth/RegisterPage.jsx'
import TransactionsPage from './pages/transactions/TransactionsPage.jsx'
import AccountsPage from './pages/accounts/AccountsPage.jsx'
import CategoriesPage from './pages/categories/CategoriesPage.jsx'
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
          <Route index element={<PlaceholderPage title="Огляд" />} />
          <Route path="transactions" element={<TransactionsPage />} />
          <Route path="budgets" element={<PlaceholderPage title="Бюджети" />} />
          <Route path="analytics" element={<PlaceholderPage title="Аналітика" />} />
          <Route path="accounts" element={<AccountsPage />} />
          <Route path="categories" element={<CategoriesPage />} />
          <Route path="recurring" element={<PlaceholderPage title="Регулярні платежі" />} />
          <Route path="settings" element={<PlaceholderPage title="Налаштування" />} />
          <Route path="*" element={<Navigate to="/" replace />} />
        </Route>
      </Route>
    </Routes>
  )
}
