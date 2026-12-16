import { useState, type FormEvent } from 'react'
import { useLocation, useParams } from 'react-router'
import BackLink from '../components/BackLink'
import RoleCheckboxes from '../components/RoleCheckboxes'
import { errorMessage, request } from '../lib/api'
import type { Employee } from '../lib/types'
import { useConfirm } from '../lib/useConfirm'
import { useFetch } from '../lib/useFetch'

export default function EmployeePage() {
  const { id } = useParams()
  const location = useLocation()
  const { data: employee, error, reload } = useFetch<Employee>(`/employees/${id}`)
  const justInvited = (location.state as { justInvited?: boolean } | null)?.justInvited

  if (error) return <p className="error">{error}</p>
  if (!employee) return <p className="muted">Loading…</p>

  return (
    <>
      <div className="page-header">
        <div>
          <BackLink to="/employees">Back to employees</BackLink>
          <h1>
            {employee.fullName}{' '}
            <span className={employee.status === 'Active' ? 'badge ok' : 'badge'}>{employee.status}</span>
          </h1>
          <p className="subtitle">{employee.email ?? 'Email removed'}</p>
        </div>
      </div>

      {justInvited && (
        <p className="notice">Invite email is on its way. They can sign in once they set a password.</p>
      )}

      {/* key: reset the forms after a reload so they show the saved values. */}
      <DetailsForm key={`details-${employee.fullName}-${employee.phone}`} employee={employee} onSaved={reload} />
      <RolesForm key={`roles-${employee.roles.join()}`} employee={employee} onSaved={reload} />
      <AccessPanel employee={employee} onChanged={reload} />
    </>
  )
}

function DetailsForm({ employee, onSaved }: { employee: Employee; onSaved: () => void }) {
  const [fullName, setFullName] = useState(employee.fullName)
  const [phone, setPhone] = useState(employee.phone ?? '')
  const [employeeCode, setEmployeeCode] = useState(employee.employeeCode ?? '')
  const [error, setError] = useState('')
  const [saved, setSaved] = useState(false)

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError('')
    setSaved(false)
    try {
      await request(`/employees/${employee.id}`, {
        method: 'PUT',
        body: { fullName, phone: phone.trim() || null, employeeCode: employeeCode.trim() || null },
      })
      setSaved(true)
      onSaved()
    } catch (err) {
      setError(errorMessage(err))
    }
  }

  return (
    <form className="panel section form-wide" onSubmit={handleSubmit}>
      <h2>Details</h2>
      <div className="row">
        <label className="grow">
          <span>Full name</span>
          <input value={fullName} onChange={e => setFullName(e.target.value)} required maxLength={150} />
        </label>
        <label>
          <span>Phone</span>
          <input type="tel" value={phone} onChange={e => setPhone(e.target.value)} placeholder="+919876543210" />
        </label>
        <label>
          <span>Employee code</span>
          <input value={employeeCode} onChange={e => setEmployeeCode(e.target.value)} maxLength={20} />
        </label>
      </div>
      {error && <p className="error">{error}</p>}
      <div className="actions">
        <button type="submit">Save details</button>
        {saved && <span className="success">Saved</span>}
      </div>
    </form>
  )
}

function RolesForm({ employee, onSaved }: { employee: Employee; onSaved: () => void }) {
  const [roles, setRoles] = useState(employee.roles)
  const [error, setError] = useState('')
  const [saved, setSaved] = useState(false)

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError('')
    setSaved(false)
    try {
      await request(`/employees/${employee.id}/roles`, { method: 'PUT', body: { roles } })
      setSaved(true)
      onSaved()
    } catch (err) {
      setError(errorMessage(err))
    }
  }

  return (
    <form className="panel section" onSubmit={handleSubmit}>
      <h2>Roles</h2>
      <p className="muted">Changes apply the next time they sign in.</p>
      <RoleCheckboxes value={roles} onChange={setRoles} />
      {error && <p className="error">{error}</p>}
      <div className="actions">
        <button type="submit" disabled={roles.length === 0}>
          Save roles
        </button>
        {saved && <span className="success">Saved</span>}
      </div>
    </form>
  )
}

function AccessPanel({ employee, onChanged }: { employee: Employee; onChanged: () => void }) {
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')
  const active = employee.status === 'Active'
  const { confirm, dialog } = useConfirm()

  async function run(action: string, confirmText?: string) {
    if (confirmText && !(await confirm(confirmText))) return
    setError('')
    setMessage('')
    try {
      await request(`/employees/${employee.id}/${action}`, { method: 'POST' })
      if (action === 'resend-invite') setMessage('A new invite email is on its way.')
      onChanged()
    } catch (err) {
      setError(errorMessage(err))
    }
  }

  if (employee.status === 'Anonymised') return null

  return (
    <section className="panel section">
      {dialog}
      <div className="section-header">
        <div>
          <h2>Access</h2>
          <p className="muted">
            {active ? 'Can sign in.' : 'Cannot sign in. Their past work stays on record.'}
          </p>
        </div>
        <span className="spacer" />
        {active && (
          <button className="secondary" onClick={() => run('resend-invite')}>
            Resend invite
          </button>
        )}
        {active ? (
          <button
            className="secondary danger-text"
            onClick={() => run('deactivate', `Deactivate ${employee.fullName}? They won't be able to sign in.`)}
          >
            Deactivate
          </button>
        ) : (
          <>
            <button
              className="secondary danger-text"
              onClick={() =>
                run(
                  'anonymise',
                  `Erase ${employee.fullName}'s personal data? Their name, phone, employee code and login are removed for good. Orders they handled are kept. This can't be undone.`,
                )
              }
            >
              Erase personal data
            </button>
            <button onClick={() => run('reactivate')}>Reactivate</button>
          </>
        )}
      </div>
      {message && <p className="success">{message}</p>}
      {error && <p className="error">{error}</p>}
    </section>
  )
}
