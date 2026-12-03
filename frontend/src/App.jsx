import { Route, Routes } from 'react-router'
import AppLayout from './components/layout/AppLayout.jsx'
import PlaceholderPage from './pages/PlaceholderPage.jsx'
import { navItems } from './components/layout/navItems.js'

export default function App() {
  return (
    <Routes>
      <Route element={<AppLayout />}>
        {navItems.map((item) => (
          <Route
            key={item.to}
            index={item.to === '/'}
            path={item.to === '/' ? undefined : item.to.slice(1)}
            element={<PlaceholderPage title={item.label} />}
          />
        ))}
      </Route>
    </Routes>
  )
}
