import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { organizationsApi } from '../api/endpoints'
import { ApiError } from '../api/client'
import { Modal } from '../components/Modal'
import { ListToolbar, Pager } from '../components/ListControls'
import { usePagedList } from '../components/usePagedList'
import type { OrganizationListItem } from '../types'

export function OrganizationsPage() {
  const navigate = useNavigate()
  const [creating, setCreating] = useState(false)
  const { search, changeSearch, page, setPage, data, error } =
    usePagedList<OrganizationListItem>((params) => organizationsApi.page(params))

  if (error) return <div className="empty">{error}</div>

  return (
    <div className="stack">
      <div className="page-header">
        <div>
          <h1>Organisations</h1>
          <p className="muted">Client companies and their contacts.</p>
        </div>
        <button className="btn btn-primary" onClick={() => setCreating(true)}>
          + New organisation
        </button>
      </div>

      <ListToolbar search={search} onSearch={changeSearch} placeholder="Search organisations…" />

      {!data ? (
        <div className="empty">Loading organisations…</div>
      ) : data.items.length === 0 ? (
        <div className="card empty">No organisations match.</div>
      ) : (
        <>
          <div className="card" style={{ padding: 0 }}>
            <table className="table">
              <thead>
                <tr>
                  <th>Name</th>
                  <th className="num">Contacts</th>
                  <th className="num">Projects</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((o) => (
                  <tr key={o.id} className="row-link" onClick={() => navigate(`/organizations/${o.id}`)}>
                    <td><strong>{o.name}</strong></td>
                    <td className="num">{o.contactCount}</td>
                    <td className="num">{o.projectCount}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pager page={page} totalPages={data.totalPages} totalCount={data.totalCount} onPage={setPage} />
        </>
      )}

      {creating && (
        <CreateOrganizationModal
          onClose={() => setCreating(false)}
          onCreated={(org) => {
            setCreating(false)
            navigate(`/organizations/${org.id}`)
          }}
        />
      )}
    </div>
  )
}

function CreateOrganizationModal({
  onClose,
  onCreated,
}: {
  onClose: () => void
  onCreated: (org: OrganizationListItem) => void
}) {
  const [name, setName] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setError(null)
    setSubmitting(true)
    try {
      onCreated(await organizationsApi.create({ name }))
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not create the organisation.')
      setSubmitting(false)
    }
  }

  return (
    <Modal title="New organisation" onClose={onClose}>
      <form onSubmit={submit}>
        <div className="field">
          <label htmlFor="org-name">Company name</label>
          <input id="org-name" value={name} onChange={(e) => setName(e.target.value)} required />
        </div>
        {error && <p className="error-text">{error}</p>}
        <div className="row between" style={{ marginTop: '0.5rem' }}>
          <button type="button" className="btn" onClick={onClose}>
            Cancel
          </button>
          <button type="submit" className="btn btn-primary" disabled={submitting}>
            {submitting ? 'Creating…' : 'Create organisation'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
