import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { dashboardApi } from '../api/endpoints'
import { useAuth } from '../auth/AuthContext'
import { StatusBadge, PriorityBadge } from '../components/StatusBadge'
import { formatDate } from '../components/format'
import type { DashboardSummary } from '../types'
import './dashboard.css'

export function DashboardPage() {
  const { user, isConsultant } = useAuth()
  const [summary, setSummary] = useState<DashboardSummary | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    dashboardApi
      .summary()
      .then(setSummary)
      .catch(() => setError('Could not load your dashboard.'))
  }, [])

  if (error) return <div className="empty">{error}</div>
  if (!summary) return <div className="empty">Loading dashboard…</div>

  const stats = [
    { label: 'projects', value: summary.totalProjects },
    { label: 'active', value: summary.activeProjects },
    { label: 'open tickets', value: summary.openTickets },
    { label: 'documents', value: summary.totalDocuments },
  ]

  const statusTotal = summary.projectsByStatus.reduce((sum, r) => sum + r.count, 0)

  return (
    <div className="stack">
      <div className="page-header">
        <div>
          <h1>Welcome back, {user?.displayName.split(' ')[0]}</h1>
          <p className="muted">
            {isConsultant ? 'Portfolio overview across all clients.' : 'Here is where things stand on your engagements.'}
          </p>
        </div>
      </div>

      <div className="stat-grid">
        {stats.map((s) => (
          <div key={s.label} className="card stat-card">
            <span className="stat-value">{s.value}</span>
            <span className="stat-label muted">{s.label}</span>
          </div>
        ))}
      </div>

      <div className="dashboard-columns">
        <div className="card">
          <h3 className="card-title">Projects by status</h3>
          {summary.projectsByStatus.length === 0 ? (
            <p className="muted">No projects yet.</p>
          ) : (
            <div className="status-list">
              {summary.projectsByStatus.map((row) => (
                <div key={row.status} className="status-row">
                  <div className="row between">
                    <StatusBadge value={row.status} />
                    <strong>{row.count}</strong>
                  </div>
                  <div className="status-bar">
                    <span style={{ width: `${statusTotal ? (row.count / statusTotal) * 100 : 0}%` }} />
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>

        <div className="card">
          <div className="row between card-title">
            <h3>Recent tickets</h3>
            <Link to="/tickets">view all</Link>
          </div>
          {summary.recentTickets.length === 0 ? (
            <p className="muted">No tickets raised yet.</p>
          ) : (
            <ul className="ticket-feed">
              {summary.recentTickets.map((t) => (
                <li key={t.id} className="ticket-feed-item">
                  <Link to={`/tickets/${t.id}`} className="ticket-feed-main">
                    <span className="ticket-feed-title">{t.title}</span>
                    <span className="ticket-feed-sub muted">{t.projectName}</span>
                  </Link>
                  <div className="ticket-feed-meta">
                    <PriorityBadge value={t.priority} />
                    <StatusBadge value={t.status} />
                    <span className="ticket-feed-date muted">{formatDate(t.updatedAt)}</span>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </div>
      </div>
    </div>
  )
}
