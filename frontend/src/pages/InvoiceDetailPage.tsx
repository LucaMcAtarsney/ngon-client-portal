import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { invoicesApi } from '../api/endpoints'
import { ApiError } from '../api/client'
import { useAuth } from '../auth/AuthContext'
import { StatusBadge } from '../components/StatusBadge'
import { formatCurrency, formatDate } from '../components/format'
import type { InvoiceDetail } from '../types'
import './invoice.css'

const NEXT_STATUS: Record<string, string[]> = {
  Draft: ['Sent', 'Cancelled'],
  Sent: ['Paid', 'Cancelled'],
  Paid: [],
  Cancelled: [],
}

export function InvoiceDetailPage() {
  const { id = '' } = useParams()
  const { isConsultant } = useAuth()
  const [detail, setDetail] = useState<InvoiceDetail | null>(null)
  const [error, setError] = useState<string | null>(null)

  const load = () => invoicesApi.get(id).then(setDetail).catch(() => setError('Could not load this invoice.'))

  useEffect(() => {
    load()
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [id])

  if (error) return <div className="empty">{error}</div>
  if (!detail) return <div className="empty">Loading invoice…</div>

  const { invoice, notes, lines } = detail

  const setStatus = async (status: string) => {
    try {
      await invoicesApi.updateStatus(id, status)
      await load()
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not update the invoice.')
    }
  }

  return (
    <div className="stack">
      <div className="invoice-actions-bar">
        <Link to="/invoices" className="muted">
          ← Invoices
        </Link>
        <div className="row" style={{ gap: '0.5rem' }}>
          {isConsultant &&
            NEXT_STATUS[invoice.status]?.map((s) => (
              <button key={s} className="btn btn-sm" onClick={() => setStatus(s)}>
                Mark {s.toLowerCase()}
              </button>
            ))}
          <button className="btn btn-sm" onClick={() => window.print()}>
            Print / Save PDF
          </button>
        </div>
      </div>

      <div className="invoice-sheet card">
        <div className="invoice-head">
          <div>
            <div className="invoice-brand">
              <span className="brand-name">ngon</span>
              <span className="brand-path">/client-portal</span>
            </div>
            <p className="muted" style={{ margin: '0.35rem 0 0', fontSize: '0.8rem' }}>Invoice</p>
          </div>
          <div className="invoice-head-right">
            <h1>{invoice.number}</h1>
            <StatusBadge value={invoice.isOverdue ? 'Overdue' : invoice.status} />
          </div>
        </div>

        <div className="invoice-meta">
          <div>
            <span className="muted">Billed to</span>
            <p>{invoice.clientName}</p>
          </div>
          <div>
            <span className="muted">Engagement</span>
            <p>
              <Link to={`/projects/${invoice.projectId}`}>{invoice.projectName}</Link>
            </p>
          </div>
          <div>
            <span className="muted">Issued</span>
            <p>{formatDate(invoice.issueDate)}</p>
          </div>
          <div>
            <span className="muted">Due</span>
            <p>{formatDate(invoice.dueDate)}</p>
          </div>
        </div>

        <table className="table invoice-lines-table">
          <thead>
            <tr>
              <th>Description</th>
              <th className="num">Qty</th>
              <th className="num">Unit price</th>
              <th className="num">Amount</th>
            </tr>
          </thead>
          <tbody>
            {lines.map((l) => (
              <tr key={l.id}>
                <td>{l.description}</td>
                <td className="num">{l.quantity}</td>
                <td className="num">{formatCurrency(l.unitPrice)}</td>
                <td className="num">{formatCurrency(l.lineTotal)}</td>
              </tr>
            ))}
          </tbody>
          <tfoot>
            <tr>
              <td colSpan={3} className="num invoice-total-label">Total due</td>
              <td className="num invoice-total-amount">{formatCurrency(invoice.total)}</td>
            </tr>
          </tfoot>
        </table>

        {notes && (
          <div className="invoice-notes">
            <span className="muted">Notes</span>
            <p>{notes}</p>
          </div>
        )}
      </div>
    </div>
  )
}
