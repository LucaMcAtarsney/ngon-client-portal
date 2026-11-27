const MODEL = 'qwen2.5:3b'

/**
 * Shown wherever an AI feature would appear when the local model isn't running.
 * Explains, in a couple of steps, how to enable it locally — so the feature
 * reads as "set me up", not "broken".
 */
export function OfflineHint({ compact = false }: { compact?: boolean }) {
  return (
    <div className={`offline-hint ${compact ? 'offline-hint--compact' : ''}`}>
      <p className="offline-hint-lead">
        The ngon assistant runs on a local AI model, so your data never leaves your machine. It isn’t running
        right now — to switch it on:
      </p>
      <ol className="offline-hint-steps">
        <li>
          Install <a href="https://ollama.com" target="_blank" rel="noreferrer">Ollama</a>.
        </li>
        <li>
          Pull the model: <code>ollama pull {MODEL}</code>
        </li>
        <li>
          Start it: <code>ollama serve</code>
        </li>
      </ol>
      <p className="muted offline-hint-foot">It connects automatically — no keys or configuration needed.</p>
    </div>
  )
}
