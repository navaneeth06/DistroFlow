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

  if (status >= 500) return 'Something went wrong. Please try again.'
  return problem?.title ?? `Request failed (${status}).`
}

type RequestOptions = {
  method?: string
  body?: unknown
  headers?: Record<string, string>
}

export async function request<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const headers: Record<string, string> = { ...options.headers }
  if (options.body !== undefined) headers['Content-Type'] = 'application/json'

  const response = await fetch(`/api/v1${path}`, {
    method: options.method ?? 'GET',
    headers,
    body: options.body === undefined ? undefined : JSON.stringify(options.body),
  })

  if (!response.ok) {
    const problem = await response.json().catch(() => null)
    throw new ApiError(response.status, problemMessage(response.status, problem), problem?.errors)
  }

  if (response.status === 204) return undefined as T
  return response.json()
}
