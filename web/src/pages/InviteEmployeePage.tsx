import { useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { Roles } from '../auth/roles'
import BackLink from '../components/BackLink'
import RoleCheckboxes from '../components/RoleCheckboxes'
import { errorMessage, request } from '../lib/api'
import type { Employee } from '../lib/types'

type InviteResponse = { employee: Employee; inviteEmailSent: boolean }

export default function InviteEmployeePage() {
  const navigate = useNavigate()
  const [fullName, setFullName] = useState('')
  const [email, setEmail] = useState('')
  const [phone, setPhone] = useState('')
  const [employeeCode, setEmployeeCode] = useState('')
  const [roles, setRoles] = useState<string[]>([Roles.SalesStaff])
  const [error, setError] = useState('')
  const [saving, setSaving] = useState(false)

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError('')
    setSaving(true)
    try {
      const result = await request<InviteResponse>('/employees', {
        method: 'POST',
        body: { fullName, email, phone: phone.trim() || null, employeeCode: employeeCode.trim() || null, roles },
      })
      navigate(`/employees/${result.employee.id}`, { state: { inviteEmailSent: result.inviteEmailSent } })
    } catch (err) {
      setError(errorMessage(err))
      setSaving(false)
    }
  }

  return (
    <>
      <div className="page-header">
        <div>
          <BackLink to="/employees">Back to employees</BackLink>
          <h1>Invite employee</h1>
          <p className="subtitle">They get an email with a link to set their own password.</p>
        </div>
      </div>
      <form className="panel form" onSubmit={handleSubmit}>
        <div className="row">
          <label className="grow">
            <span>Full name</span>
            <input value={fullName} onChange={e => setFullName(e.target.value)} required maxLength={150} />
          </label>
          <label>
            <span>Employee code (optional)</span>
            <input value={employeeCode} onChange={e => setEmployeeCode(e.target.value)} maxLength={20} />
          </label>
        </div>
        <div className="row">
          <label className="grow">
            <span>Work email</span>
            <input type="email" value={email} onChange={e => setEmail(e.target.value)} required maxLength={256} />
          </label>
          <label>
            <span>Phone (optional)</span>
            <input type="tel" value={phone} onChange={e => setPhone(e.target.value)} placeholder="+919876543210" />
          </label>
        </div>
        <fieldset>
          <legend>Roles</legend>
          <RoleCheckboxes value={roles} onChange={setRoles} />
        </fieldset>
        {error && <p className="error">{error}</p>}
        <div className="actions">
          <button type="submit" disabled={saving || roles.length === 0}>
            {saving ? 'Sending…' : 'Send invite'}
          </button>
          <Link to="/employees">Cancel</Link>
        </div>
      </form>
    </>
  )
}
