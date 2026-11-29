import { useEffect, useState, type FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { clientsApi, organizationsApi } from '../api/endpoints'
import { ApiError } from '../api/client'
import { Modal } from '../components/Modal'
import { StatusBadge } from '../components/StatusBadge'
import { formatDate } from '../components/format'
import type { OrganizationDetail } from '../types'

export function OrganizationDetailPage() {
  const { id = '' } = useParams()
  const navigate = useNavigate()
  const [detail, setDetail] = useState<OrganizationDetail | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [addingContact, setAddingContact] = useState(false)

  const load = () => organizationsApi.get(id).then(setDetail).catch(() => setError('Could not load this organisation.'))

  useEffect(() => {
    load()
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [id])

  if (error) return <div className="empty">{error}</div>
  if (!detail) return <div className="empty">Loading organisation…</div>

  const { organization, contacts, projects } = detail

  return (
    <div className="stack">
      <div>
        <Link to="/organizations" className="muted">
          ← Organisations
        </Link>
      </div>

      <div className="page-header">
        <div>
          <h1>{organization.name}</h1>
          <p className="muted">
            {organization.contactCount} contact{organization.contactCount === 1 ? '' : 's'} ·{' '}
            {organization.projectCount} engagement{organization.projectCount === 1 ? '' : 's'}
          </p>
        </div>
        <button className="btn btn-primary" onClick={() => setAddingContact(true)}>
          + Add contact
        </button>
      </div>

      <div className="card" style={{ padding: 0 }}>
        <div className="panel-bar">
          <span>Contacts</span>
          <span className="muted">{contacts.length}</span>
        </div>
        {contacts.length === 0 ? (
          <p className="empty">No contacts yet.</p>
        ) : (
          <table className="table">
            <thead>
              <tr>
                <th>Name</th>
                <th>Email</th>
                <th className="num">Projects</th>
              </tr>
            </thead>
            <tbody>
              {contacts.map((c) => (
                <tr key={c.id} className="row-link" onClick={() => navigate(`/clients/${c.id}`)}>
                  <td><strong>{c.displayName}</strong></td>
                  <td className="muted">{c.email}</td>
                  <td className="num">{c.projectCount}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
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
                <th>Owner</th>
                <th>Status</th>
                <th>Start</th>
              </tr>
            </thead>
            <tbody>
              {projects.map((p) => (
                <tr key={p.id} className="row-link" onClick={() => navigate(`/projects/${p.id}`)}>
                  <td><strong>{p.name}</strong></td>
                  <td className="muted">{p.clientName}</td>
                  <td><StatusBadge value={p.status} /></td>
                  <td className="muted">{formatDate(p.startDate)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>

      {addingContact && (
        <AddContactModal
          organizationId={id}
          onClose={() => setAddingContact(false)}
          onAdded={() => {
            setAddingContact(false)
            load()
          }}
        />
      )}
    </div>
  )
}

function AddContactModal({
  organizationId,
  onClose,
  onAdded,
}: {
  organizationId: string
  onClose: () => void
  onAdded: () => void
}) {
  const [displayName, setDisplayName] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setError(null)
    setSubmitting(true)
    try {
      await clientsApi.create({ email, displayName, password, organizationId })
      onAdded()
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not add the contact.')
      setSubmitting(false)
    }
  }

  return (
    <Modal title="Add contact" onClose={onClose}>
      <form onSubmit={submit}>
        <div className="field">
          <label htmlFor="c-name">Full name</label>
          <input id="c-name" value={displayName} onChange={(e) => setDisplayName(e.target.value)} required />
        </div>
        <div className="field">
          <label htmlFor="c-email">Email</label>
          <input id="c-email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} required />
        </div>
        <div className="field">
          <label htmlFor="c-pass">Temporary password</label>
          <input id="c-pass" type="text" value={password} onChange={(e) => setPassword(e.target.value)} minLength={8} required />
          <span className="muted" style={{ fontSize: '0.78rem' }}>They can change it after signing in.</span>
        </div>
        {error && <p className="error-text">{error}</p>}
        <div className="row between" style={{ marginTop: '0.5rem' }}>
          <button type="button" className="btn" onClick={onClose}>
            Cancel
          </button>
          <button type="submit" className="btn btn-primary" disabled={submitting}>
            {submitting ? 'Adding…' : 'Add contact'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
