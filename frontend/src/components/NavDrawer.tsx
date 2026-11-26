import { useEffect } from 'react'
import { NavLink } from 'react-router-dom'

interface NavItem {
  to: string
  label: string
  end?: boolean
}

const baseItems: NavItem[] = [
  { to: '/', label: 'dashboard', end: true },
  { to: '/projects', label: 'projects' },
  { to: '/tickets', label: 'tickets' },
  { to: '/invoices', label: 'invoices' },
]

export function NavDrawer({
  open,
  onClose,
  isConsultant,
}: {
  open: boolean
  onClose: () => void
  isConsultant: boolean
}) {
  // Close on Escape while open.
  useEffect(() => {
    if (!open) return
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') onClose()
    }
    document.addEventListener('keydown', onKey)
    return () => document.removeEventListener('keydown', onKey)
  }, [open, onClose])

  const items = isConsultant ? [...baseItems, { to: '/clients', label: 'clients' }] : baseItems

  return (
    <>
      <div className={`drawer-backdrop ${open ? 'open' : ''}`} onClick={onClose} aria-hidden />
      <aside className={`nav-drawer ${open ? 'open' : ''}`} aria-hidden={!open}>
        <div className="drawer-head">
          <span className="drawer-title muted">navigation</span>
          <button className="btn-ghost" onClick={onClose} aria-label="Close menu">
            [ close ]
          </button>
        </div>
        <nav className="drawer-nav">
          {items.map((item, i) => (
            <NavLink
              key={item.to}
              to={item.to}
              end={item.end}
              onClick={onClose}
              className="drawer-link"
              style={{ transitionDelay: open ? `${80 + i * 45}ms` : '0ms' }}
            >
              <span className="drawer-slash">/</span>
              {item.label}
            </NavLink>
          ))}
        </nav>
      </aside>
    </>
  )
}
