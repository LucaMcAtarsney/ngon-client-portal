import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { dashboardApi } from '../api/endpoints'
import { useAuth } from '../auth/AuthContext'
import { StatusBadge, PriorityBadge } from '../components/StatusBadge'
import { formatDateTime } from '../components/format'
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
    { label: 'Projects', value: summary.totalProjects },
    { label: 'Active', value: summary.activeProjects },
    { label: 'Open tickets', value: summary.openTickets },
    { label: 'Documents', value: summary.totalDocuments },
  ]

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
          <h3>Projects by status</h3>
          {summary.projectsByStatus.length === 0 ? (
            <p className="muted">No projects yet.</p>
          ) : (
            <div className="status-list">
              {summary.projectsByStatus.map((row) => (
                <div key={row.status} className="row between status-row">
                  <StatusBadge value={row.status} />
                  <strong>{row.count}</strong>
                </div>
              ))}
            </div>
          )}
        </div>

        <div className="card">
          <div className="row between">
            <h3>Recent tickets</h3>
            <Link to="/tickets">View all</Link>
          </div>
          {summary.recentTickets.length === 0 ? (
            <p className="muted">No tickets raised yet.</p>
          ) : (
            <table className="table">
              <tbody>
                {summary.recentTickets.map((t) => (
                  <tr key={t.id}>
                    <td>
                      <Link to={`/tickets/${t.id}`}>{t.title}</Link>
                      <div className="muted" style={{ fontSize: '0.78rem' }}>{t.projectName}</div>
                    </td>
                    <td><PriorityBadge value={t.priority} /></td>
                    <td><StatusBadge value={t.status} /></td>
                    <td className="muted" style={{ fontSize: '0.78rem' }}>{formatDateTime(t.updatedAt)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </div>
      </div>
    </div>
  )
}
