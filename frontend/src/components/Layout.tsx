import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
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
          <div className="brand">
            <span className="brand-mark">◆</span> Ngon Client Portal
          </div>
          <nav className="app-nav">
            <NavLink to="/" end>
              Dashboard
            </NavLink>
            <NavLink to="/projects">Projects</NavLink>
            <NavLink to="/tickets">Tickets</NavLink>
          </nav>
          <div className="app-user">
            <div className="app-user-info">
              <strong>{user?.displayName}</strong>
              <span className="muted">{isConsultant ? 'Consultant' : (user?.companyName ?? 'Client')}</span>
            </div>
            <button className="btn btn-secondary btn-sm" onClick={handleLogout}>
              Sign out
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
