import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { clientsApi } from '../api/endpoints'
import { ApiError } from '../api/client'
import { Modal } from '../components/Modal'
import { ListToolbar, Pager } from '../components/ListControls'
import { usePagedList } from '../components/usePagedList'
import type { ClientListItem } from '../types'

export function ClientsPage() {
  const navigate = useNavigate()
  const [creating, setCreating] = useState(false)
  const { search, changeSearch, page, setPage, data, error } =
    usePagedList<ClientListItem>((params) => clientsApi.page(params))

  if (error) return <div className="empty">{error}</div>

  return (
    <div className="stack">
      <div className="page-header">
        <div>
          <h1>Clients</h1>
          <p className="muted">Accounts you manage and their engagements.</p>
        </div>
        <button className="btn btn-primary" onClick={() => setCreating(true)}>
          + New client
        </button>
      </div>

      <ListToolbar search={search} onSearch={changeSearch} placeholder="Search by name, company or email…" />

      {!data ? (
        <div className="empty">Loading clients…</div>
      ) : data.items.length === 0 ? (
        <div className="card empty">No clients match.</div>
      ) : (
        <>
          <div className="card" style={{ padding: 0 }}>
            <table className="table">
              <thead>
                <tr>
                  <th>Name</th>
                  <th>Company</th>
                  <th>Email</th>
                  <th className="num">Projects</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((c) => (
                  <tr key={c.id} className="row-link" onClick={() => navigate(`/clients/${c.id}`)}>
                    <td><strong>{c.displayName}</strong></td>
                    <td className="muted">{c.companyName ?? '—'}</td>
                    <td className="muted">{c.email}</td>
                    <td className="num">{c.projectCount}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pager page={page} totalPages={data.totalPages} totalCount={data.totalCount} onPage={setPage} />
        </>
      )}

      {creating && (
        <CreateClientModal
          onClose={() => setCreating(false)}
          onCreated={(client) => {
            setCreating(false)
            navigate(`/clients/${client.id}`)
          }}
        />
      )}
    </div>
  )
}

function CreateClientModal({
  onClose,
  onCreated,
}: {
  onClose: () => void
  onCreated: (client: ClientListItem) => void
}) {
  const [displayName, setDisplayName] = useState('')
  const [companyName, setCompanyName] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setError(null)
    setSubmitting(true)
    try {
      const client = await clientsApi.create({
        email,
        displayName,
        companyName: companyName || undefined,
        password,
      })
      onCreated(client)
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not create the client.')
      setSubmitting(false)
    }
  }

  return (
    <Modal title="New client" onClose={onClose}>
      <form onSubmit={submit}>
        <div className="field">
          <label htmlFor="client-name">Full name</label>
          <input id="client-name" value={displayName} onChange={(e) => setDisplayName(e.target.value)} required />
        </div>
        <div className="field">
          <label htmlFor="client-company">Company (optional)</label>
          <input id="client-company" value={companyName} onChange={(e) => setCompanyName(e.target.value)} />
        </div>
        <div className="field">
          <label htmlFor="client-email">Email</label>
          <input id="client-email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} required />
        </div>
        <div className="field">
          <label htmlFor="client-password">Temporary password</label>
          <input
            id="client-password"
            type="text"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            minLength={8}
            required
          />
          <span className="muted" style={{ fontSize: '0.78rem' }}>
            Share this with the client; they can change it after signing in.
          </span>
        </div>
        {error && <p className="error-text">{error}</p>}
        <div className="row between" style={{ marginTop: '0.5rem' }}>
          <button type="button" className="btn" onClick={onClose}>
            Cancel
          </button>
          <button type="submit" className="btn btn-primary" disabled={submitting}>
            {submitting ? 'Creating…' : 'Create client'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
