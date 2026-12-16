import { useState, type FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router'
import AuthLayout from '../components/AuthLayout'
import PasswordInput from '../components/PasswordInput'
import { errorMessage, request } from '../lib/api'

// Opened from the invite email: /set-password?userId=...&token=...
export default function SetPasswordPage() {
  const [params] = useSearchParams()
  const userId = params.get('userId')
  const token = params.get('token')
  const [password, setPassword] = useState('')
  const [confirmPassword, setConfirmPassword] = useState('')
  const [error, setError] = useState('')
  const [saving, setSaving] = useState(false)
  const [done, setDone] = useState(false)

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError('')
    if (password !== confirmPassword) {
      setError('The two passwords do not match.')
      return
    }
    setSaving(true)
    try {
      await request('/auth/set-password', { method: 'POST', body: { userId, token, newPassword: password } })
      setDone(true)
    } catch (err) {
      setError(errorMessage(err))
    } finally {
      setSaving(false)
    }
  }

  if (!userId || !token) {
    return (
      <AuthLayout>
        <h1>This link is incomplete</h1>
        <p className="muted">Open the link from your invite email again, or ask your administrator to resend it.</p>
      </AuthLayout>
    )
  }

  if (done) {
    return (
      <AuthLayout>
        <h1>Your password is set</h1>
        <p className="muted">You can now sign in with your work email.</p>
        <Link className="button" to="/login">
          Go to sign in
        </Link>
      </AuthLayout>
    )
  }

  return (
    <AuthLayout>
      <form onSubmit={handleSubmit}>
        <h1>Set your password</h1>
        <p className="muted">At least 8 characters, with upper and lower case letters, a number and a symbol.</p>
        <label>
          <span>New password</span>
          <PasswordInput
            autoComplete="new-password"
            value={password}
            onChange={e => setPassword(e.target.value)}
            required
            minLength={8}
            autoFocus
          />
        </label>
        <label>
          <span>Confirm password</span>
          <PasswordInput
            autoComplete="new-password"
            value={confirmPassword}
            onChange={e => setConfirmPassword(e.target.value)}
            required
          />
        </label>
        {error && <p className="error">{error}</p>}
        <button type="submit" disabled={saving}>
          {saving ? 'Saving…' : 'Set password'}
        </button>
      </form>
    </AuthLayout>
  )
}
