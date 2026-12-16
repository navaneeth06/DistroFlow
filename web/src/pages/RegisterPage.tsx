import { useState, type FormEvent } from 'react'
import { Link, Navigate, useNavigate } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import AddressFields from '../components/AddressFields'
import AuthLayout from '../components/AuthLayout'
import PasswordInput from '../components/PasswordInput'
import { errorMessage, request } from '../lib/api'

export default function RegisterPage() {
  const { session, signIn } = useAuth()
  const navigate = useNavigate()
  const [businessName, setBusinessName] = useState('')
  const [address, setAddress] = useState({ addressLine: '', city: '', state: '', pinCode: '' })
  const [ownerFullName, setOwnerFullName] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [confirmPassword, setConfirmPassword] = useState('')
  const [error, setError] = useState('')
  const [submitting, setSubmitting] = useState(false)

  if (session) return <Navigate to="/dashboard" replace />

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError('')

    if (password !== confirmPassword) {
      setError('The two passwords do not match.')
      return
    }

    setSubmitting(true)
    try {
      // The time zone defaults to India (Asia/Kolkata) on the server and can be changed in Settings.
      await request('/auth/register', { method: 'POST', body: { businessName, ...address, ownerFullName, email, password } })
      await signIn(email, password)
      navigate('/dashboard', { replace: true })
    } catch (err) {
      setError(errorMessage(err))
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <AuthLayout>
      <form onSubmit={handleSubmit}>
        <h1>Create your account</h1>
        <p className="muted">For distributors. You'll be the administrator and can invite your team later.</p>
        <label>
          <span>Business name</span>
          <input value={businessName} onChange={e => setBusinessName(e.target.value)} required minLength={2} autoFocus />
        </label>
        <AddressFields value={address} onChange={setAddress} />
        <label>
          <span>Your name</span>
          <input value={ownerFullName} onChange={e => setOwnerFullName(e.target.value)} required minLength={2} />
        </label>
        <label>
          <span>Work email</span>
          <input type="email" autoComplete="email" value={email} onChange={e => setEmail(e.target.value)} required />
          <small className="muted">Also saved as your business email. You can change it later in Settings.</small>
        </label>
        <label>
          <span>Password</span>
          <PasswordInput
            autoComplete="new-password"
            value={password}
            onChange={e => setPassword(e.target.value)}
            required
            minLength={8}
          />
          <small className="muted">At least 8 characters, with upper and lower case letters, a number and a symbol.</small>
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
        <button type="submit" disabled={submitting}>
          {submitting ? 'Creating account…' : 'Create account'}
        </button>
      </form>
      <p className="auth-switch muted">
        Already have an account? <Link to="/login">Sign in</Link>
      </p>
    </AuthLayout>
  )
}
