import { useEffect, useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { projectsApi, ticketsApi, aiApi } from '../api/endpoints'
import { ApiError } from '../api/client'
import { useAiStatus } from '../ai/useAiStatus'
import { Modal } from '../components/Modal'
import { StatusBadge, PriorityBadge } from '../components/StatusBadge'
import { ListToolbar, Pager } from '../components/ListControls'
import { usePagedList } from '../components/usePagedList'
import { formatDateTime } from '../components/format'
import type { Project, Ticket } from '../types'

const PRIORITIES = ['Low', 'Medium', 'High', 'Critical']
const TICKET_STATUSES = ['Open', 'InProgress', 'Resolved', 'Closed']

export function TicketsPage() {
  const navigate = useNavigate()
  const [creating, setCreating] = useState(false)
  const { search, changeSearch, status, changeStatus, page, setPage, data, error } =
    usePagedList<Ticket>((params) => ticketsApi.page(params))

  if (error) return <div className="empty">{error}</div>

  return (
    <div className="stack">
      <div className="page-header">
        <div>
          <h1>Support tickets</h1>
          <p className="muted">Questions and issues across your engagements.</p>
        </div>
        <button className="btn btn-primary" onClick={() => setCreating(true)}>
          + Raise ticket
        </button>
      </div>

      <ListToolbar
        search={search}
        onSearch={changeSearch}
        placeholder="Search tickets…"
        status={status}
        statusOptions={TICKET_STATUSES}
        onStatus={changeStatus}
      />

      {!data ? (
        <div className="empty">Loading tickets…</div>
      ) : data.items.length === 0 ? (
        <div className="card empty">No tickets match.</div>
      ) : (
        <>
          <div className="card" style={{ padding: 0 }}>
            <table className="table">
              <thead>
                <tr>
                  <th>Title</th>
                  <th>Project</th>
                  <th>Priority</th>
                  <th>Status</th>
                  <th>Updated</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((t) => (
                  <tr key={t.id} className="row-link" onClick={() => navigate(`/tickets/${t.id}`)}>
                    <td>
                      <strong>{t.title}</strong>
                      <div className="muted" style={{ fontSize: '0.78rem' }}>
                        {t.commentCount} comment{t.commentCount === 1 ? '' : 's'}
                      </div>
                    </td>
                    <td className="muted">{t.projectName}</td>
                    <td><PriorityBadge value={t.priority} /></td>
                    <td><StatusBadge value={t.status} /></td>
                    <td className="muted">{formatDateTime(t.updatedAt)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pager page={page} totalPages={data.totalPages} totalCount={data.totalCount} onPage={setPage} />
        </>
      )}

      {creating && (
        <CreateTicketModal
          onClose={() => setCreating(false)}
          onCreated={(ticket) => {
            setCreating(false)
            navigate(`/tickets/${ticket.id}`)
          }}
        />
      )}
    </div>
  )
}

function CreateTicketModal({
  onClose,
  onCreated,
}: {
  onClose: () => void
  onCreated: (ticket: Ticket) => void
}) {
  const [projects, setProjects] = useState<Project[]>([])
  const [projectId, setProjectId] = useState('')
  const aiStatus = useAiStatus()
  const [title, setTitle] = useState('')
  const [description, setDescription] = useState('')
  const [priority, setPriority] = useState('Medium')
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)
  const [suggesting, setSuggesting] = useState(false)
  const [suggestionReason, setSuggestionReason] = useState<string | null>(null)

  useEffect(() => {
    projectsApi.list().then(setProjects).catch(() => setError('Could not load your projects.'))
  }, [])

  const suggestPriority = async () => {
    setSuggesting(true)
    setSuggestionReason(null)
    try {
      const result = await aiApi.suggestPriority(title, description)
      setPriority(result.priority)
      setSuggestionReason(result.reason)
    } catch {
      setSuggestionReason(null)
    } finally {
      setSuggesting(false)
    }
  }

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setError(null)
    setSubmitting(true)
    try {
      const ticket = await ticketsApi.create({ projectId, title, description, priority })
      onCreated(ticket)
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not raise the ticket.')
      setSubmitting(false)
    }
  }

  return (
    <Modal title="Raise a support ticket" onClose={onClose}>
      <form onSubmit={submit}>
        <div className="field">
          <label htmlFor="ticket-project">Project</label>
          <select id="ticket-project" value={projectId} onChange={(e) => setProjectId(e.target.value)} required>
            <option value="" disabled>
              Select a project…
            </option>
            {projects.map((p) => (
              <option key={p.id} value={p.id}>
                {p.name}
              </option>
            ))}
          </select>
        </div>
        <div className="field">
          <label htmlFor="ticket-title">Title</label>
          <input id="ticket-title" value={title} onChange={(e) => setTitle(e.target.value)} required />
        </div>
        <div className="field">
          <div className="row between">
            <label htmlFor="ticket-priority">Priority</label>
            {aiStatus?.available && (
              <button
                type="button"
                className="btn-ghost"
                onClick={suggestPriority}
                disabled={suggesting || !title.trim()}
              >
                {suggesting ? '[ thinking… ]' : '[ suggest ]'}
              </button>
            )}
          </div>
          <select id="ticket-priority" value={priority} onChange={(e) => setPriority(e.target.value)}>
            {PRIORITIES.map((p) => (
              <option key={p} value={p}>
                {p}
              </option>
            ))}
          </select>
          {suggestionReason && <p className="muted" style={{ margin: '0.4rem 0 0', fontSize: '0.8rem' }}>{suggestionReason}</p>}
        </div>
        <div className="field">
          <label htmlFor="ticket-desc">Description</label>
          <textarea id="ticket-desc" value={description} onChange={(e) => setDescription(e.target.value)} />
        </div>
        {error && <p className="error-text">{error}</p>}
        <div className="row between" style={{ marginTop: '0.5rem' }}>
          <button type="button" className="btn btn-secondary" onClick={onClose}>
            Cancel
          </button>
          <button type="submit" className="btn btn-primary" disabled={submitting}>
            {submitting ? 'Submitting…' : 'Raise ticket'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
