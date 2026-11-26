import { useEffect, useRef, useState } from 'react'
import { ApiError } from '../api/client'
import { useAiStatus } from './useAiStatus'
import './ai.css'

interface AiPanelProps {
  /** Short label for the action, e.g. "Summarise thread". */
  action: string
  /** Starts the stream, pushing deltas to onChunk; resolves when complete. */
  run: (onChunk: (text: string) => void, signal: AbortSignal) => Promise<void>
}

/**
 * A terminal-style assistant panel: a trigger, a streamed monospace readout and
 * a blinking cursor while the local model generates. Hidden affordance when the
 * model is offline so the UI degrades gracefully.
 */
export function AiPanel({ action, run }: AiPanelProps) {
  const status = useAiStatus()
  const [output, setOutput] = useState('')
  const [running, setRunning] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const abortRef = useRef<AbortController | null>(null)

  useEffect(() => () => abortRef.current?.abort(), [])

  const start = async () => {
    setOutput('')
    setError(null)
    setRunning(true)
    const controller = new AbortController()
    abortRef.current = controller
    try {
      await run((chunk) => setOutput((prev) => prev + chunk), controller.signal)
    } catch (err) {
      if (!controller.signal.aborted) {
        setError(err instanceof ApiError ? err.message : 'The assistant is unavailable right now.')
      }
    } finally {
      setRunning(false)
    }
  }

  const offline = status != null && !status.available

  return (
    <div className="ai-panel">
      <div className="ai-bar">
        <span className="ai-label">
          <span className="ai-dot" aria-hidden /> assistant
          {status?.model ? <span className="muted"> · {status.model}</span> : null}
        </span>
        <button className="btn btn-sm" onClick={start} disabled={running || offline}>
          {running ? 'generating…' : action}
        </button>
      </div>
      <div className="ai-body">
        {offline ? (
          <p className="muted ai-hint">Model offline — start Ollama locally to enable the assistant.</p>
        ) : error ? (
          <p className="error-text">{error}</p>
        ) : output ? (
          <pre className="ai-output">
            {output}
            {running && <span className="ai-cursor">▍</span>}
          </pre>
        ) : (
          <p className="muted ai-hint">
            {running ? <span className="ai-cursor">▍</span> : `Runs locally — no data leaves the machine.`}
          </p>
        )}
      </div>
    </div>
  )
}
