import { useState, type ReactNode } from 'react'
import { request } from '../lib/api'
import { AuthContext } from './AuthContext'
import { clearSession, loadSession, saveSession, type Session } from './session'

type LoginResponse = { accessToken: string; expiresAtUtc: string }
type Me = { roles: string[] }

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(loadSession)

  async function signIn(email: string, password: string) {
    const login = await request<LoginResponse>('/auth/login', {
      method: 'POST',
      body: { email, password },
    })

    const me = await request<Me>('/me', {
      headers: { Authorization: `Bearer ${login.accessToken}` },
    })

    const next = { token: login.accessToken, expiresAtUtc: login.expiresAtUtc, roles: me.roles }
    saveSession(next)
    setSession(next)
  }

  function signOut() {
    clearSession()
    setSession(null)
  }

  return <AuthContext.Provider value={{ session, signIn, signOut }}>{children}</AuthContext.Provider>
}
