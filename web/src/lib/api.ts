import { clearSession, loadSession } from '../auth/session'

type ProblemDetails = {
  title?: string
  detail?: string
  errors?: Record<string, string[]>
}

export class ApiError extends Error {
  status: number
  fieldErrors: Record<string, string[]>

  constructor(status: number, message: string, fieldErrors: Record<string, string[]> = {}) {
    super(message)
    this.status = status
    this.fieldErrors = fieldErrors
  }
}

export function problemMessage(status: number, problem: ProblemDetails | null): string {
  if (problem?.detail) return problem.detail

  const firstFieldError = Object.values(problem?.errors ?? {})[0]?.[0]
  if (firstFieldError) return firstFieldError

  if (status === 429) return 'Too many attempts. Please wait a minute and try again.'
  if (status >= 500) return 'Something went wrong. Please try again.'
  return problem?.title ?? `Request failed (${status}).`
}

export function errorMessage(err: unknown): string {
  return err instanceof ApiError ? err.message : 'Could not reach the server.'
}

type RequestOptions = {
  method?: string
  body?: unknown
  headers?: Record<string, string>
  // A retailer's shop token. When set, the employee session is left out entirely.
  token?: string
}

export async function request<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const headers: Record<string, string> = { ...options.headers }
  let body: BodyInit | undefined
  if (options.body instanceof FormData) {
    // No Content-Type here: the browser adds it with the multipart boundary.
    body = options.body
  } else if (options.body !== undefined) {
    headers['Content-Type'] = 'application/json'
    body = JSON.stringify(options.body)
  }

  const session = options.token ? null : loadSession()
  const token = options.token ?? session?.token
  if (token) headers['Authorization'] = `Bearer ${token}`

  const response = await fetch(`/api/v1${path}`, {
    method: options.method ?? 'GET',
    headers,
    body,
  })

  // A rejected token means the session is over, so send the user back to sign in.
  if (response.status === 401 && session) {
    clearSession()
    window.location.assign('/login')
  }

  if (!response.ok) {
    const problem = await response.json().catch(() => null)
    throw new ApiError(response.status, problemMessage(response.status, problem), problem?.errors)
  }

  // No body: 204 No Content, or 202 Accepted for work that finishes in the background.
  if (response.status === 204 || response.status === 202) return undefined as T
  // In dev a stopped API or proxy answers with index.html instead of JSON.
  if (!response.headers.get('Content-Type')?.includes('json')) {
    throw new ApiError(response.status, 'Unexpected response from the server. Is the API running?')
  }
  return response.json()
}
