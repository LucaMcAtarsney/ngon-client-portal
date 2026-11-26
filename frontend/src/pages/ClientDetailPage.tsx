import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { clientsApi } from '../api/endpoints'
import { StatusBadge } from '../components/StatusBadge'
import { formatDate } from '../components/format'
import type { ClientDetail } from '../types'

export function ClientDetailPage() {
  const { id = '' } = useParams()
  const navigate = useNavigate()
  const [detail, setDetail] = useState<ClientDetail | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    clientsApi.get(id).then(setDetail).catch(() => setError('Could not load this client.'))
  }, [id])

  if (error) return <div className="empty">{error}</div>
  if (!detail) return <div className="empty">Loading client…</div>

  const { client, projects } = detail

  return (
    <div className="stack">
      <div>
        <Link to="/clients" className="muted">
          ← Clients
        </Link>
      </div>

      <div className="page-header">
        <div>
          <h1>{client.displayName}</h1>
          <p className="muted">
            {client.companyName ? `${client.companyName} · ` : ''}
            {client.email}
          </p>
        </div>
      </div>

      <div className="card" style={{ padding: 0 }}>
        <div className="panel-bar">
          <span>Engagements</span>
          <span className="muted">{projects.length}</span>
        </div>
        {projects.length === 0 ? (
          <p className="empty">No engagements yet.</p>
        ) : (
          <table className="table">
            <thead>
              <tr>
                <th>Name</th>
                <th>Status</th>
                <th>Start</th>
                <th>Docs</th>
                <th>Open tickets</th>
              </tr>
            </thead>
            <tbody>
              {projects.map((p) => (
                <tr key={p.id} className="row-link" onClick={() => navigate(`/projects/${p.id}`)}>
                  <td><strong>{p.name}</strong></td>
                  <td><StatusBadge value={p.status} /></td>
                  <td className="muted">{formatDate(p.startDate)}</td>
                  <td>{p.documentCount}</td>
                  <td>{p.openTicketCount}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
    </div>
  )
}
