import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { ThemeToggle } from './ThemeToggle'
import { CommandPalette } from './CommandPalette'
import { NotificationBell } from './NotificationBell'
import { AssistantWidget } from '../ai/AssistantWidget'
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
      <aside className="sidebar">
        <NavLink to="/" className="brand" end>
          <span className="brand-name">ngon</span>
          <span className="brand-path">/client-portal</span>
        </NavLink>

        <button
          className="sidebar-search"
          onClick={() => window.dispatchEvent(new Event('open-command-palette'))}
        >
          <span>search…</span>
          <kbd>⌘K</kbd>
        </button>

        <nav className="sidebar-nav">
          <NavLink to="/" className="side-link" end>
            <span className="side-slash">/</span>dashboard
          </NavLink>
          <NavLink to="/projects" className="side-link">
            <span className="side-slash">/</span>projects
          </NavLink>
          <NavLink to="/tickets" className="side-link">
            <span className="side-slash">/</span>tickets
          </NavLink>
          <NavLink to="/invoices" className="side-link">
            <span className="side-slash">/</span>invoices
          </NavLink>
          <NavLink to="/activity" className="side-link">
            <span className="side-slash">/</span>activity
          </NavLink>
          {isConsultant && (
            <NavLink to="/clients" className="side-link">
              <span className="side-slash">/</span>clients
            </NavLink>
          )}
          {isConsultant && (
            <NavLink to="/organizations" className="side-link">
              <span className="side-slash">/</span>organisations
            </NavLink>
          )}
        </nav>

        <div className="sidebar-foot">
          <NavLink to="/settings" className="sidebar-user">
            <strong>{user?.displayName}</strong>
            <span className="muted">{isConsultant ? 'consultant' : (user?.companyName ?? 'client')}</span>
          </NavLink>
          <div className="row between">
            <div className="row" style={{ gap: '0.9rem' }}>
              <NotificationBell />
              <ThemeToggle />
            </div>
            <button className="btn-ghost" onClick={handleLogout}>
              [ sign out ]
            </button>
          </div>
        </div>
      </aside>

      <main className="app-main">
        <Outlet />
      </main>

      <CommandPalette />
      <AssistantWidget />
    </div>
  )
}
