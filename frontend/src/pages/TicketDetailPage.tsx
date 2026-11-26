import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ticketsApi, aiApi } from '../api/endpoints'
import { ApiError } from '../api/client'
import { useAuth } from '../auth/AuthContext'
import { AiPanel } from '../ai/AiPanel'
import { useAiStatus } from '../ai/useAiStatus'
import { StatusBadge, PriorityBadge } from '../components/StatusBadge'
import { formatDateTime } from '../components/format'
import type { TicketDetail } from '../types'
import './ticket.css'

const TICKET_STATUSES = ['Open', 'InProgress', 'Resolved', 'Closed']

export function TicketDetailPage() {
  const { id = '' } = useParams()
  const { user, isConsultant } = useAuth()
  const aiStatus = useAiStatus()
  const [detail, setDetail] = useState<TicketDetail | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [comment, setComment] = useState('')
  const [posting, setPosting] = useState(false)
  const [drafting, setDrafting] = useState(false)
  const draftAbort = useRef<AbortController | null>(null)

  const load = () => ticketsApi.get(id).then(setDetail).catch(() => setError('Could not load this ticket.'))

  useEffect(() => {
    load()
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [id])

  if (error) return <div className="empty">{error}</div>
  if (!detail) return <div className="empty">Loading ticket…</div>

  const { ticket, comments } = detail

  const addComment = async (e: FormEvent) => {
    e.preventDefault()
    if (!comment.trim()) return
    setPosting(true)
    try {
      await ticketsApi.addComment(id, comment.trim())
      setComment('')
      await load()
    } catch {
      setError('Could not post your comment.')
    } finally {
      setPosting(false)
    }
  }

  const changeStatus = async (status: string) => {
    try {
      await ticketsApi.updateStatus(id, status)
      await load()
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not update status.')
    }
  }

  const draftWithAi = async () => {
    setComment('')
    setDrafting(true)
    const controller = new AbortController()
    draftAbort.current = controller
    try {
      await aiApi.draftReply(id, (chunk) => setComment((prev) => prev + chunk), controller.signal)
    } catch {
      if (!controller.signal.aborted) setError('The assistant could not draft a reply.')
    } finally {
      setDrafting(false)
    }
  }

  return (
    <div className="stack">
      <div>
        <Link to="/tickets" className="muted">
          ← Tickets
        </Link>
      </div>

      <div className="page-header">
        <div>
          <h1>{ticket.title}</h1>
          <p className="muted">
            <Link to={`/projects/${ticket.projectId}`}>{ticket.projectName}</Link> · Raised by {ticket.createdByName} ·{' '}
            {formatDateTime(ticket.createdAt)}
          </p>
        </div>
        <div className="row" style={{ gap: '0.5rem' }}>
          <PriorityBadge value={ticket.priority} />
          {isConsultant ? (
            <select value={ticket.status} onChange={(e) => changeStatus(e.target.value)} aria-label="Ticket status">
              {TICKET_STATUSES.map((s) => (
                <option key={s} value={s}>
                  {s}
                </option>
              ))}
            </select>
          ) : (
            <StatusBadge value={ticket.status} />
          )}
        </div>
      </div>

      {ticket.description && (
        <div className="card">
          <p style={{ margin: 0, whiteSpace: 'pre-wrap' }}>{ticket.description}</p>
        </div>
      )}

      <AiPanel action="Summarise thread" run={(onChunk, signal) => aiApi.ticketSummary(id, onChunk, signal)} />

      <div className="card">
        <h3>Conversation</h3>
        {comments.length === 0 ? (
          <p className="muted">No comments yet.</p>
        ) : (
          <div className="comment-thread">
            {comments.map((c) => (
              <div key={c.id} className={`comment ${c.authorUserId === user?.id ? 'comment-mine' : ''}`}>
                <div className="comment-meta">
                  <strong>{c.authorName}</strong>
                  <span className="muted">{formatDateTime(c.createdAt)}</span>
                </div>
                <p className="comment-body">{c.body}</p>
              </div>
            ))}
          </div>
        )}

        <form onSubmit={addComment} className="comment-form">
          <textarea
            value={comment}
            onChange={(e) => setComment(e.target.value)}
            placeholder="Write a reply…"
            rows={3}
          />
          <div className="row between" style={{ marginTop: '0.5rem' }}>
            {isConsultant && aiStatus?.available ? (
              <button type="button" className="btn-ghost" onClick={draftWithAi} disabled={drafting}>
                {drafting ? '[ drafting… ]' : '[ draft with AI ]'}
              </button>
            ) : (
              <span />
            )}
            <button type="submit" className="btn btn-primary" disabled={posting || drafting || !comment.trim()}>
              {posting ? 'Posting…' : 'Post comment'}
            </button>
          </div>
        </form>
      </div>
    </div>
  )
}
