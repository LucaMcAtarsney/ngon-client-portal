import { useState } from 'react'
import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { ThemeToggle } from './ThemeToggle'
import { NavDrawer } from './NavDrawer'
import './layout.css'

export function Layout() {
  const { user, isConsultant, logout } = useAuth()
  const navigate = useNavigate()
  const [menuOpen, setMenuOpen] = useState(false)

  const handleLogout = () => {
    logout()
    navigate('/login')
  }

  return (
    <div className="app-shell">
      <header className="app-header">
        <div className="app-header-inner">
          <div className="header-left">
            <button
              className={`menu-btn ${menuOpen ? 'is-open' : ''}`}
              onClick={() => setMenuOpen((v) => !v)}
              aria-label="Toggle navigation"
              aria-expanded={menuOpen}
            >
              <span />
              <span />
              <span />
            </button>
            <NavLink to="/" className="brand" end>
              <span className="brand-name">ngon</span>
              <span className="brand-path">/client-portal</span>
            </NavLink>
          </div>

          <div className="app-user">
            <span className="app-user-name">
              {user?.displayName}
              <span className="muted"> · {isConsultant ? 'consultant' : (user?.companyName ?? 'client')}</span>
            </span>
            <ThemeToggle />
            <button className="btn-ghost" onClick={handleLogout}>
              [ sign out ]
            </button>
          </div>
        </div>
      </header>

      <NavDrawer open={menuOpen} onClose={() => setMenuOpen(false)} isConsultant={isConsultant} />

      <main className="app-main">
        <Outlet />
      </main>
    </div>
  )
}
