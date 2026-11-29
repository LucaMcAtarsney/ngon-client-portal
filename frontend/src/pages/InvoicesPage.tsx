import { useEffect, useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { invoicesApi, projectsApi } from '../api/endpoints'
import { ApiError } from '../api/client'
import { useAuth } from '../auth/AuthContext'
import { Modal } from '../components/Modal'
import { StatusBadge } from '../components/StatusBadge'
import { ListToolbar, Pager } from '../components/ListControls'
import { usePagedList } from '../components/usePagedList'
import { formatCurrency, formatDate } from '../components/format'
import type { Invoice, Project } from '../types'

const INVOICE_STATUSES = ['Draft', 'Sent', 'Paid', 'Cancelled']

export function InvoicesPage() {
  const { isConsultant } = useAuth()
  const navigate = useNavigate()
  const [creating, setCreating] = useState(false)
  const { search, changeSearch, status, changeStatus, page, setPage, data, error } =
    usePagedList<Invoice>((params) => invoicesApi.page(params))

  if (error) return <div className="empty">{error}</div>

  return (
    <div className="stack">
      <div className="page-header">
        <div>
          <h1>Invoices</h1>
          <p className="muted">{isConsultant ? 'Billing across all engagements.' : 'Your invoices.'}</p>
        </div>
        {isConsultant && (
          <button className="btn btn-primary" onClick={() => setCreating(true)}>
            + New invoice
          </button>
        )}
      </div>

      <ListToolbar
        search={search}
        onSearch={changeSearch}
        placeholder="Search by number or project…"
        status={status}
        statusOptions={INVOICE_STATUSES}
        onStatus={changeStatus}
      />

      {!data ? (
        <div className="empty">Loading invoices…</div>
      ) : data.items.length === 0 ? (
        <div className="card empty">No invoices match.</div>
      ) : (
        <>
          <div className="card" style={{ padding: 0 }}>
            <table className="table">
              <thead>
                <tr>
                  <th>Number</th>
                  {isConsultant && <th>Client</th>}
                  <th>Project</th>
                  <th>Due</th>
                  <th className="num">Total</th>
                  <th>Status</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((inv) => (
                  <tr key={inv.id} className="row-link" onClick={() => navigate(`/invoices/${inv.id}`)}>
                    <td><strong>{inv.number}</strong></td>
                    {isConsultant && <td className="muted">{inv.clientName}</td>}
                    <td className="muted">{inv.projectName}</td>
                    <td className="muted">{formatDate(inv.dueDate)}</td>
                    <td className="num">{formatCurrency(inv.total)}</td>
                    <td><StatusBadge value={inv.isOverdue ? 'Overdue' : inv.status} /></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pager page={page} totalPages={data.totalPages} totalCount={data.totalCount} onPage={setPage} />
        </>
      )}

      {creating && (
        <CreateInvoiceModal
          onClose={() => setCreating(false)}
          onCreated={(inv) => {
            setCreating(false)
            navigate(`/invoices/${inv.id}`)
          }}
        />
      )}
    </div>
  )
}

interface DraftLine {
  description: string
  quantity: string
  unitPrice: string
}

function plusDays(days: number): string {
  const d = new Date()
  d.setDate(d.getDate() + days)
  return d.toISOString().slice(0, 10)
}

function CreateInvoiceModal({
  onClose,
  onCreated,
}: {
  onClose: () => void
  onCreated: (invoice: Invoice) => void
}) {
  const [projects, setProjects] = useState<Project[]>([])
  const [projectId, setProjectId] = useState('')
  const [dueDate, setDueDate] = useState(() => plusDays(30))
  const [notes, setNotes] = useState('')
  const [lines, setLines] = useState<DraftLine[]>([{ description: '', quantity: '1', unitPrice: '' }])
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  useEffect(() => {
    projectsApi.list().then(setProjects).catch(() => setError('Could not load projects.'))
  }, [])

  const setLine = (index: number, patch: Partial<DraftLine>) =>
    setLines((prev) => prev.map((l, i) => (i === index ? { ...l, ...patch } : l)))

  const addLine = () => setLines((prev) => [...prev, { description: '', quantity: '1', unitPrice: '' }])
  const removeLine = (index: number) => setLines((prev) => prev.filter((_, i) => i !== index))

  const total = lines.reduce((sum, l) => sum + (Number(l.quantity) || 0) * (Number(l.unitPrice) || 0), 0)

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setError(null)
    setSubmitting(true)
    try {
      const invoice = await invoicesApi.create({
        projectId,
        dueDate,
        notes: notes || undefined,
        lines: lines.map((l) => ({
          description: l.description,
          quantity: Number(l.quantity) || 0,
          unitPrice: Number(l.unitPrice) || 0,
        })),
      })
      onCreated(invoice)
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not create the invoice.')
      setSubmitting(false)
    }
  }

  return (
    <Modal title="New invoice" onClose={onClose}>
      <form onSubmit={submit}>
        <div className="field">
          <label htmlFor="inv-project">Engagement</label>
          <select id="inv-project" value={projectId} onChange={(e) => setProjectId(e.target.value)} required>
            <option value="" disabled>
              Select an engagement…
            </option>
            {projects.map((p) => (
              <option key={p.id} value={p.id}>
                {p.name} — {p.clientName}
              </option>
            ))}
          </select>
        </div>

        <div className="field">
          <label>Line items</label>
          <div className="invoice-lines">
            {lines.map((line, i) => (
              <div key={i} className="invoice-line">
                <input
                  aria-label="Description"
                  placeholder="Description"
                  value={line.description}
                  onChange={(e) => setLine(i, { description: e.target.value })}
                  required
                />
                <input
                  aria-label="Quantity"
                  type="number"
                  min="0"
                  step="0.5"
                  value={line.quantity}
                  onChange={(e) => setLine(i, { quantity: e.target.value })}
                  required
                />
                <input
                  aria-label="Unit price"
                  type="number"
                  min="0"
                  step="0.01"
                  placeholder="0.00"
                  value={line.unitPrice}
                  onChange={(e) => setLine(i, { unitPrice: e.target.value })}
                  required
                />
                <button
                  type="button"
                  className="btn-ghost"
                  onClick={() => removeLine(i)}
                  disabled={lines.length === 1}
                  aria-label="Remove line"
                >
                  ×
                </button>
              </div>
            ))}
          </div>
          <button type="button" className="btn btn-sm" style={{ marginTop: '0.5rem' }} onClick={addLine}>
            + Add line
          </button>
        </div>

        <div className="row between invoice-total-row">
          <span className="muted">Total</span>
          <strong>{formatCurrency(total)}</strong>
        </div>

        <div className="field">
          <label htmlFor="inv-due">Due date</label>
          <input id="inv-due" type="date" value={dueDate} onChange={(e) => setDueDate(e.target.value)} required />
        </div>
        <div className="field">
          <label htmlFor="inv-notes">Notes (optional)</label>
          <textarea id="inv-notes" value={notes} onChange={(e) => setNotes(e.target.value)} rows={2} />
        </div>

        {error && <p className="error-text">{error}</p>}
        <div className="row between" style={{ marginTop: '0.5rem' }}>
          <button type="button" className="btn" onClick={onClose}>
            Cancel
          </button>
          <button type="submit" className="btn btn-primary" disabled={submitting}>
            {submitting ? 'Creating…' : 'Create invoice'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
