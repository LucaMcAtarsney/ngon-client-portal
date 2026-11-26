import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { ThemeToggle } from './ThemeToggle'
import './layout.css'

export function Layout() {
  const { user, isConsultant, logout } = useAuth()
  const navigate = useNavigate()

  const handleLogout = () => {
    logout()
    navigate('/login')
  }

  return (
    <div className="app-shell">
      <header className="app-header">
        <div className="app-header-inner">
          <NavLink to="/" className="brand" end>
            <span className="brand-name">ngon</span>
            <span className="brand-path">/client-portal</span>
          </NavLink>

          <nav className="app-nav">
            <NavLink to="/" end>
              dashboard
            </NavLink>
            <NavLink to="/projects">projects</NavLink>
            <NavLink to="/tickets">tickets</NavLink>
            <NavLink to="/invoices">invoices</NavLink>
            {isConsultant && <NavLink to="/clients">clients</NavLink>}
          </nav>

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
      <main className="app-main">
        <Outlet />
      </main>
    </div>
  )
}
