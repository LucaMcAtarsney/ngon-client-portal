import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { activityApi } from '../api/endpoints'
import { formatDateTime } from '../components/format'
import type { ActivityItem } from '../types'
import './activity.css'

export function ActivityPage() {
  const [events, setEvents] = useState<ActivityItem[] | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    activityApi
      .recent(100)
      .then(setEvents)
      .catch(() => setError('Could not load the activity log.'))
  }, [])

  if (error) return <div className="empty">{error}</div>
  if (!events) return <div className="empty">Loading activity…</div>

  return (
    <div className="stack">
      <div className="page-header">
        <div>
          <h1>Activity</h1>
          <p className="muted">A chronological log of what has happened across your engagements.</p>
        </div>
      </div>

      {events.length === 0 ? (
        <div className="card empty">No activity yet.</div>
      ) : (
        <ol className="activity-log">
          {events.map((e) => (
            <li key={e.id} className="activity-row">
              <time className="activity-time muted">{formatDateTime(e.createdAt)}</time>
              <span className="activity-rail" aria-hidden />
              <div className="activity-main">
                <span className="activity-tag">{e.entityType.toLowerCase()}</span>
                <span className="activity-text">
                  <strong>{e.actorName}</strong>{' '}
                  {e.linkPath ? <Link to={e.linkPath}>{e.summary}</Link> : e.summary}
                </span>
              </div>
            </li>
          ))}
        </ol>
      )}
    </div>
  )
}
