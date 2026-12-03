import { useCallback, useEffect, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { notificationsApi } from '../api/endpoints'
import { formatDateTime } from './format'
import type { NotificationItem } from '../types'
import './notification-bell.css'

const POLL_MS = 60_000

export function NotificationBell() {
  const navigate = useNavigate()
  const [open, setOpen] = useState(false)
  const [items, setItems] = useState<NotificationItem[]>([])
  const [unread, setUnread] = useState(0)
  const rootRef = useRef<HTMLDivElement>(null)

  const refreshCount = useCallback(() => {
    notificationsApi
      .unreadCount()
      .then((r) => setUnread(r.count))
      .catch(() => {})
  }, [])

  // Poll the unread count in the background.
  useEffect(() => {
    refreshCount()
    const id = setInterval(refreshCount, POLL_MS)
    return () => clearInterval(id)
  }, [refreshCount])

  // Load the list when the panel opens; close on outside click / Escape.
  useEffect(() => {
    if (!open) return
    notificationsApi.recent(20).then(setItems).catch(() => {})

    const onClick = (e: MouseEvent) => {
      if (rootRef.current && !rootRef.current.contains(e.target as Node)) setOpen(false)
    }
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') setOpen(false)
    }
    document.addEventListener('mousedown', onClick)
    document.addEventListener('keydown', onKey)
    return () => {
      document.removeEventListener('mousedown', onClick)
      document.removeEventListener('keydown', onKey)
    }
  }, [open])

  const openItem = async (item: NotificationItem) => {
    setOpen(false)
    if (!item.isRead) {
      setItems((prev) => prev.map((n) => (n.id === item.id ? { ...n, isRead: true } : n)))
      setUnread((c) => Math.max(0, c - 1))
      notificationsApi.markRead(item.id).catch(() => {})
    }
    if (item.linkPath) navigate(item.linkPath)
  }

  const markAll = async () => {
    setItems((prev) => prev.map((n) => ({ ...n, isRead: true })))
    setUnread(0)
    notificationsApi.markAllRead().catch(() => {})
  }

  return (
    <div className="bell-root" ref={rootRef}>
      <button
        className="bell-btn"
        onClick={() => setOpen((v) => !v)}
        aria-label={`Notifications${unread ? `, ${unread} unread` : ''}`}
      >
        <svg className="bell-icon" viewBox="0 0 24 24" aria-hidden>
          <path
            d="M6 9.5a6 6 0 0 1 12 0c0 4.5 1.8 5.5 1.8 5.5H4.2S6 14 6 9.5z"
            fill="none"
            stroke="currentColor"
            strokeWidth="1.6"
            strokeLinejoin="round"
          />
          <path d="M10 18.5a2 2 0 0 0 4 0" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" />
        </svg>
        {unread > 0 && <span className="bell-badge">{unread > 9 ? '9+' : unread}</span>}
      </button>

      {open && (
        <div className="bell-panel">
          <div className="bell-head">
            <span className="muted">notifications</span>
            {unread > 0 && (
              <button className="btn-ghost" onClick={markAll}>
                mark all read
              </button>
            )}
          </div>
          {items.length === 0 ? (
            <div className="bell-empty muted">Nothing yet.</div>
          ) : (
            <ul className="bell-list">
              {items.map((n) => (
                <li
                  key={n.id}
                  className={`bell-item ${n.isRead ? '' : 'unread'}`}
                  onClick={() => openItem(n)}
                >
                  <span className="bell-msg">{n.message}</span>
                  <time className="bell-time muted">{formatDateTime(n.createdAt)}</time>
                </li>
              ))}
            </ul>
          )}
        </div>
      )}
    </div>
  )
}
