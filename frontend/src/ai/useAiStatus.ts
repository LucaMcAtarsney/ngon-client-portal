import { useEffect, useState } from 'react'
import { aiApi } from '../api/endpoints'
import type { AiStatus } from '../types'

// Cache the status probe for the session so every panel doesn't re-ask.
let cached: Promise<AiStatus> | null = null

export function useAiStatus(): AiStatus | null {
  const [status, setStatus] = useState<AiStatus | null>(null)

  useEffect(() => {
    cached ??= aiApi.status().catch(() => ({ available: false, model: '' }))
    let active = true
    cached.then((s) => {
      if (active) setStatus(s)
    })
    return () => {
      active = false
    }
  }, [])

  return status
}
