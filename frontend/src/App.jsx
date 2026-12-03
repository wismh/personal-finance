import { Route, Routes } from 'react-router'
import AuthedShell from './components/layout/AuthedShell.jsx'
import PlaceholderPage from './pages/PlaceholderPage.jsx'
import LoginPage from './pages/auth/LoginPage.jsx'
import RegisterPage from './pages/auth/RegisterPage.jsx'
import { PublicOnly, RequireAuth } from './auth/RouteGuards.jsx'
import { navItems } from './components/layout/navItems.js'

export default function App() {
  return (
    <Routes>
      <Route element={<PublicOnly />}>
        <Route path="login" element={<LoginPage />} />
        <Route path="register" element={<RegisterPage />} />
      </Route>
      <Route element={<RequireAuth />}>
        <Route element={<AuthedShell />}>
          {navItems.map((item) => (
            <Route
              key={item.to}
              index={item.to === '/'}
              path={item.to === '/' ? undefined : item.to.slice(1)}
              element={<PlaceholderPage title={item.label} />}
            />
          ))}
        </Route>
      </Route>
    </Routes>
  )
}
