import { useEffect, useRef, useState, type FormEvent, type KeyboardEvent } from 'react'
import { aiApi } from '../api/endpoints'
import { ApiError } from '../api/client'
import { useAiStatus } from './useAiStatus'
import { OfflineHint } from './OfflineHint'
import './assistant-widget.css'

interface Msg {
  role: 'user' | 'assistant'
  content: string
}

const GREETING: Msg = {
  role: 'assistant',
  content: "Hi, I'm ngon. Ask me how to use the portal, or about your projects, tickets, invoices and clients.",
}

export function AssistantWidget() {
  const status = useAiStatus()
  const [open, setOpen] = useState(false)
  const [messages, setMessages] = useState<Msg[]>([GREETING])
  const [input, setInput] = useState('')
  const [sending, setSending] = useState(false)
  const scrollRef = useRef<HTMLDivElement>(null)
  const abortRef = useRef<AbortController | null>(null)

  useEffect(() => {
    scrollRef.current?.scrollTo({ top: scrollRef.current.scrollHeight })
  }, [messages, open])

  useEffect(() => () => abortRef.current?.abort(), [])

  const offline = status != null && !status.available

  const send = async (e?: FormEvent) => {
    e?.preventDefault()
    const text = input.trim()
    if (!text || sending) return

    const history = [...messages, { role: 'user' as const, content: text }]
    setMessages([...history, { role: 'assistant', content: '' }])
    setInput('')
    setSending(true)

    const controller = new AbortController()
    abortRef.current = controller
    try {
      await aiApi.chat(
        history.filter((m) => m.content),
        (chunk) =>
          setMessages((prev) =>
            prev.map((m, i) => (i === prev.length - 1 ? { ...m, content: m.content + chunk } : m)),
          ),
        controller.signal,
      )
    } catch (err) {
      if (!controller.signal.aborted) {
        const message =
          err instanceof ApiError ? err.message : 'Sorry — I could not reach the model just now.'
        setMessages((prev) =>
          prev.map((m, i) => (i === prev.length - 1 ? { ...m, content: message } : m)),
        )
      }
    } finally {
      setSending(false)
    }
  }

  const onKeyDown = (e: KeyboardEvent<HTMLTextAreaElement>) => {
    if (e.key === 'Enter' && !e.shiftKey) {
      e.preventDefault()
      send()
    }
  }

  return (
    <div className="assistant-root">
      {open && (
        <div className="assistant-panel" role="dialog" aria-label="Ask ngon">
          <div className="assistant-bar">
            <span className="assistant-title">
              <span className="assistant-dot" aria-hidden />
              <span className="assistant-label">ask ngon</span>
              {status?.model ? <span className="assistant-model muted">· {status.model}</span> : null}
            </span>
            <button className="btn-ghost" onClick={() => setOpen(false)} aria-label="Close assistant">
              [ close ]
            </button>
          </div>

          <div className="assistant-thread" ref={scrollRef}>
            {offline ? (
              <OfflineHint />
            ) : (
              messages.map((m, i) => (
                <div key={i} className={`assistant-msg assistant-msg--${m.role}`}>
                  {m.content || (sending && i === messages.length - 1 ? <span className="assistant-cursor">▍</span> : '')}
                </div>
              ))
            )}
          </div>

          {!offline && (
            <form className="assistant-input" onSubmit={send}>
              <textarea
                value={input}
                onChange={(e) => setInput(e.target.value)}
                onKeyDown={onKeyDown}
                placeholder="Ask a question…"
                rows={1}
              />
              <button type="submit" className="btn btn-primary btn-sm" disabled={sending || !input.trim()}>
                send
              </button>
            </form>
          )}
        </div>
      )}

      <button
        className={`assistant-fab ${open ? 'is-open' : ''}`}
        onClick={() => setOpen((v) => !v)}
        aria-label={open ? 'Close assistant' : 'Ask ngon'}
      >
        {open ? (
          '✕'
        ) : (
          // Monospace-style chat bubble: hairline stroke + two "message" lines.
          <svg className="assistant-fab-icon" viewBox="0 0 24 24" aria-hidden>
            <path d="M3 5h18v12H8l-5 4z" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinejoin="round" />
            <line x1="7" y1="9.5" x2="17" y2="9.5" stroke="currentColor" strokeWidth="1.6" />
            <line x1="7" y1="12.75" x2="13.5" y2="12.75" stroke="currentColor" strokeWidth="1.6" />
          </svg>
        )}
      </button>
    </div>
  )
}
