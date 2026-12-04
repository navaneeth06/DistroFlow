export type Session = {
  token: string
  expiresAtUtc: string
  roles: string[]
}

const key = 'distroflow.session'

export function isExpired(expiresAtUtc: string, now: Date = new Date()): boolean {
  return new Date(expiresAtUtc).getTime() <= now.getTime()
}

// sessionStorage: the token dies with the tab instead of lingering on shared shop PCs.
export function loadSession(): Session | null {
  const raw = sessionStorage.getItem(key)
  if (!raw) return null

  const session: Session = JSON.parse(raw)
  if (isExpired(session.expiresAtUtc)) {
    clearSession()
    return null
  }
  return session
}

export function saveSession(session: Session) {
  sessionStorage.setItem(key, JSON.stringify(session))
}

export function clearSession() {
  sessionStorage.removeItem(key)
}
