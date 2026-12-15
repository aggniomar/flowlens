import type { AuthResponse, ProblemDetails } from './types'

// Empty by default: in development Vite proxies /api to the backend, so the refresh cookie stays same-origin.
const API_BASE_URL = (import.meta.env.VITE_API_URL ?? '').replace(/\/$/, '')

/** Error thrown when the API answers with a non-2xx status (body is RFC 7807 Problem Details). */
export class ApiError extends Error {
  readonly status: number
  readonly problem: ProblemDetails | null

  constructor(status: number, problem: ProblemDetails | null) {
    super(problem?.title ?? `API request failed with status ${status}`)
    this.name = 'ApiError'
    this.status = status
    this.problem = problem
  }

  /** Last segment of the Problem Details `type`, e.g. `email-not-confirmed`. */
  get code(): string | undefined {
    return this.problem?.type?.split('/').pop()
  }
}

type SessionListener = (session: AuthResponse | null) => void

// The access token lives in memory only (never in localStorage); the refresh token is an HttpOnly cookie.
let accessToken: string | null = null
let refreshInFlight: Promise<AuthResponse | null> | null = null
const listeners = new Set<SessionListener>()

/** Stores the new session (or clears it) and notifies the listeners (AuthProvider). */
export function setSession(session: AuthResponse | null) {
  accessToken = session?.accessToken ?? null
  listeners.forEach((listener) => listener(session))
}

export function onSessionChange(listener: SessionListener): () => void {
  listeners.add(listener)
  return () => {
    listeners.delete(listener)
  }
}

/**
 * Asks for a new access token with the refresh cookie. Concurrent callers share one request:
 * sending the same refresh token twice would look like token theft to the API and close the session.
 */
export function refreshSession(): Promise<AuthResponse | null> {
  refreshInFlight ??= (async () => {
    try {
      const response = await fetch(`${API_BASE_URL}/api/v1/auth/refresh`, {
        method: 'POST',
        credentials: 'include',
      })
      const session = response.ok ? ((await response.json()) as AuthResponse) : null
      setSession(session)
      return session
    } catch {
      setSession(null)
      return null
    } finally {
      refreshInFlight = null
    }
  })()
  return refreshInFlight
}

/**
 * Calls the FlowLens API (`/api/v1/...`) and parses the JSON response.
 * Adds the Bearer token; on 401 it refreshes the session once and replays the request.
 */
export async function apiFetch<T>(path: string, init: RequestInit = {}, retry = true): Promise<T> {
  const headers = new Headers(init.headers)
  if (init.body !== undefined && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json')
  }
  const isAuthEndpoint = path.startsWith('/auth/')
  if (accessToken && !isAuthEndpoint) {
    headers.set('Authorization', `Bearer ${accessToken}`)
  }

  const response = await fetch(`${API_BASE_URL}/api/v1${path}`, {
    ...init,
    headers,
    credentials: 'include',
  })

  if (response.status === 401 && retry && !isAuthEndpoint && accessToken) {
    const session = await refreshSession()
    if (session) {
      return apiFetch<T>(path, init, false)
    }
  }

  if (!response.ok) {
    const problem = (await response.json().catch(() => null)) as ProblemDetails | null
    throw new ApiError(response.status, problem)
  }

  if (response.status === 204) {
    return undefined as T
  }

  return (await response.json()) as T
}
