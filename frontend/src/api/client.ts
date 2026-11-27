const TOKEN_KEY = 'cp.token'

const baseUrl = import.meta.env.VITE_API_URL ?? ''

export class ApiError extends Error {
  status: number

  constructor(status: number, message: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

export function getToken(): string | null {
  return localStorage.getItem(TOKEN_KEY)
}

export function setToken(token: string | null): void {
  if (token) localStorage.setItem(TOKEN_KEY, token)
  else localStorage.removeItem(TOKEN_KEY)
}

interface RequestOptions {
  method?: string
  body?: unknown
  /** When set, the body is sent as-is (e.g. FormData) without JSON encoding. */
  raw?: boolean
}

async function request<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const headers: Record<string, string> = {}
  const token = getToken()
  if (token) headers.Authorization = `Bearer ${token}`

  let body: BodyInit | undefined
  if (options.body !== undefined) {
    if (options.raw) {
      body = options.body as BodyInit
    } else {
      headers['Content-Type'] = 'application/json'
      body = JSON.stringify(options.body)
    }
  }

  const response = await fetch(`${baseUrl}${path}`, {
    method: options.method ?? 'GET',
    headers,
    body,
  })

  if (response.status === 401) {
    setToken(null)
    throw new ApiError(401, 'Your session has expired. Please sign in again.')
  }

  if (!response.ok) {
    throw new ApiError(response.status, await extractError(response))
  }

  if (response.status === 204 || response.headers.get('content-length') === '0') {
    return undefined as T
  }

  return (await response.json()) as T
}

async function streamText(
  path: string,
  onChunk: (text: string) => void,
  signal?: AbortSignal,
  body?: unknown,
): Promise<void> {
  const headers: Record<string, string> = {}
  const token = getToken()
  if (token) headers.Authorization = `Bearer ${token}`

  const init: RequestInit = { headers, signal }
  if (body !== undefined) {
    headers['Content-Type'] = 'application/json'
    init.method = 'POST'
    init.body = JSON.stringify(body)
  }

  const response = await fetch(`${baseUrl}${path}`, init)

  if (response.status === 401) {
    setToken(null)
    throw new ApiError(401, 'Your session has expired. Please sign in again.')
  }
  if (response.status === 429) {
    throw new ApiError(429, "You're sending requests too quickly — please wait a moment and try again.")
  }
  if (!response.ok || !response.body) {
    throw new ApiError(response.status, await extractError(response))
  }

  const reader = response.body.getReader()
  const decoder = new TextDecoder()
  for (;;) {
    const { done, value } = await reader.read()
    if (done) break
    onChunk(decoder.decode(value, { stream: true }))
  }
}

async function requestBlob(path: string): Promise<Blob> {
  const headers: Record<string, string> = {}
  const token = getToken()
  if (token) headers.Authorization = `Bearer ${token}`

  const response = await fetch(`${baseUrl}${path}`, { headers })

  if (response.status === 401) {
    setToken(null)
    throw new ApiError(401, 'Your session has expired. Please sign in again.')
  }
  if (!response.ok) {
    throw new ApiError(response.status, `Download failed (${response.status}).`)
  }

  return response.blob()
}

async function extractError(response: Response): Promise<string> {
  try {
    const data = await response.json()
    if (typeof data?.message === 'string') return data.message
    if (Array.isArray(data?.errors)) return data.errors.join(' ')
    return `Request failed (${response.status}).`
  } catch {
    return `Request failed (${response.status}).`
  }
}

export const api = {
  get: <T>(path: string) => request<T>(path),
  post: <T>(path: string, body?: unknown) => request<T>(path, { method: 'POST', body }),
  put: <T>(path: string, body?: unknown) => request<T>(path, { method: 'PUT', body }),
  postForm: <T>(path: string, form: FormData) =>
    request<T>(path, { method: 'POST', body: form, raw: true }),
  getBlob: (path: string) => requestBlob(path),
  stream: (path: string, onChunk: (text: string) => void, signal?: AbortSignal) =>
    streamText(path, onChunk, signal),
  streamPost: (path: string, body: unknown, onChunk: (text: string) => void, signal?: AbortSignal) =>
    streamText(path, onChunk, signal, body),
  baseUrl,
}
