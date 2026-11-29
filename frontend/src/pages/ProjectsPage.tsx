import { useEffect, useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { projectsApi } from '../api/endpoints'
import { ApiError } from '../api/client'
import { useAuth } from '../auth/AuthContext'
import { Modal } from '../components/Modal'
import { StatusBadge } from '../components/StatusBadge'
import { ListToolbar, Pager } from '../components/ListControls'
import { usePagedList } from '../components/usePagedList'
import { formatDate } from '../components/format'
import type { ClientSummary, Project } from '../types'

const PROJECT_STATUSES = ['Planning', 'Active', 'OnHold', 'Completed', 'Cancelled']

export function ProjectsPage() {
  const { isConsultant } = useAuth()
  const navigate = useNavigate()
  const [creating, setCreating] = useState(false)
  const { search, changeSearch, status, changeStatus, page, setPage, data, error } =
    usePagedList<Project>((params) => projectsApi.page(params))

  if (error) return <div className="empty">{error}</div>

  return (
    <div className="stack">
      <div className="page-header">
        <div>
          <h1>Projects</h1>
          <p className="muted">{isConsultant ? 'Every client engagement.' : 'Your engagements with us.'}</p>
        </div>
        {isConsultant && (
          <button className="btn btn-primary" onClick={() => setCreating(true)}>
            + New project
          </button>
        )}
      </div>

      <ListToolbar
        search={search}
        onSearch={changeSearch}
        placeholder="Search projects…"
        status={status}
        statusOptions={PROJECT_STATUSES}
        onStatus={changeStatus}
      />

      {!data ? (
        <div className="empty">Loading projects…</div>
      ) : data.items.length === 0 ? (
        <div className="card empty">No projects match.</div>
      ) : (
        <>
          <div className="card" style={{ padding: 0 }}>
            <table className="table">
              <thead>
                <tr>
                  <th>Name</th>
                  {isConsultant && <th>Client</th>}
                  <th>Status</th>
                  <th>Start</th>
                  <th className="num">Docs</th>
                  <th className="num">Open tickets</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((p) => (
                  <tr key={p.id} className="row-link" onClick={() => navigate(`/projects/${p.id}`)}>
                    <td><strong>{p.name}</strong></td>
                    {isConsultant && <td>{p.clientName}</td>}
                    <td><StatusBadge value={p.status} /></td>
                    <td className="muted">{formatDate(p.startDate)}</td>
                    <td className="num">{p.documentCount}</td>
                    <td className="num">{p.openTicketCount}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pager page={page} totalPages={data.totalPages} totalCount={data.totalCount} onPage={setPage} />
        </>
      )}

      {creating && (
        <CreateProjectModal
          onClose={() => setCreating(false)}
          onCreated={(project) => {
            setCreating(false)
            navigate(`/projects/${project.id}`)
          }}
        />
      )}
    </div>
  )
}

function CreateProjectModal({
  onClose,
  onCreated,
}: {
  onClose: () => void
  onCreated: (project: Project) => void
}) {
  const [clients, setClients] = useState<ClientSummary[]>([])
  const [name, setName] = useState('')
  const [description, setDescription] = useState('')
  const [clientUserId, setClientUserId] = useState('')
  const [startDate, setStartDate] = useState(() => new Date().toISOString().slice(0, 10))
  const [targetEndDate, setTargetEndDate] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  useEffect(() => {
    projectsApi.clients().then(setClients).catch(() => setError('Could not load client list.'))
  }, [])

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setError(null)
    setSubmitting(true)
    try {
      const project = await projectsApi.create({
        name,
        description,
        clientUserId,
        startDate,
        targetEndDate: targetEndDate || null,
      })
      onCreated(project)
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not create the project.')
      setSubmitting(false)
    }
  }

  return (
    <Modal title="New project" onClose={onClose}>
      <form onSubmit={submit}>
        <div className="field">
          <label htmlFor="name">Name</label>
          <input id="name" value={name} onChange={(e) => setName(e.target.value)} required />
        </div>
        <div className="field">
          <label htmlFor="client">Client</label>
          <select id="client" value={clientUserId} onChange={(e) => setClientUserId(e.target.value)} required>
            <option value="" disabled>
              Select a client…
            </option>
            {clients.map((c) => (
              <option key={c.id} value={c.id}>
                {c.displayName}
                {c.companyName ? ` — ${c.companyName}` : ''}
              </option>
            ))}
          </select>
        </div>
        <div className="field">
          <label htmlFor="description">Description</label>
          <textarea id="description" value={description} onChange={(e) => setDescription(e.target.value)} />
        </div>
        <div className="row" style={{ gap: '1rem' }}>
          <div className="field" style={{ flex: 1 }}>
            <label htmlFor="startDate">Start date</label>
            <input id="startDate" type="date" value={startDate} onChange={(e) => setStartDate(e.target.value)} required />
          </div>
          <div className="field" style={{ flex: 1 }}>
            <label htmlFor="targetEndDate">Target end (optional)</label>
            <input id="targetEndDate" type="date" value={targetEndDate} onChange={(e) => setTargetEndDate(e.target.value)} />
          </div>
        </div>
        {error && <p className="error-text">{error}</p>}
        <div className="row between" style={{ marginTop: '0.5rem' }}>
          <button type="button" className="btn btn-secondary" onClick={onClose}>
            Cancel
          </button>
          <button type="submit" className="btn btn-primary" disabled={submitting}>
            {submitting ? 'Creating…' : 'Create project'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
