import { useState, type FormEvent } from 'react'
import AddressFields from '../components/AddressFields'
import ImageUploadPanel from '../components/ImageUploadPanel'
import { errorMessage, request } from '../lib/api'
import type { Tenant } from '../lib/types'
import { useTenant } from '../lib/useTenant'

export default function SettingsPage() {
  const { tenant, reloadTenant } = useTenant()

  if (!tenant) return <p className="muted">Loading…</p>

  return (
    <>
      <div className="page-header">
        <div>
          <h1>Settings</h1>
          <p className="subtitle">How your business appears to your team and your retailers.</p>
        </div>
      </div>
      <BusinessForm tenant={tenant} onSaved={reloadTenant} />
      <ImageUploadPanel
        title="Logo"
        hint="JPEG, PNG or WebP, up to 1 MB. Shown in the top bar and on your retailers' order page."
        path="/tenant/logo"
        urlField="logoUrl"
        imageUrl={tenant.logoUrl}
        preview={url =>
          url ? (
            <img className="logo-preview" src={url} alt="" />
          ) : (
            <span className="logo-preview logo-empty">No logo</span>
          )
        }
        onChange={reloadTenant}
      />
    </>
  )
}

function BusinessForm({ tenant, onSaved }: { tenant: Tenant; onSaved: () => void }) {
  const [name, setName] = useState(tenant.name)
  const [email, setEmail] = useState(tenant.email ?? '')
  const [phone, setPhone] = useState(tenant.phone ?? '')
  const [address, setAddress] = useState({
    addressLine: tenant.addressLine ?? '',
    city: tenant.city ?? '',
    state: tenant.state ?? '',
    pinCode: tenant.pinCode ?? '',
  })
  const [error, setError] = useState('')
  const [saving, setSaving] = useState(false)
  const [saved, setSaved] = useState(false)

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError('')
    setSaved(false)
    setSaving(true)
    try {
      // The API replaces every setting, so the ones not on this form are sent back unchanged.
      const { invoicePrefix, timeZoneId } = tenant
      await request('/tenant', {
        method: 'PUT',
        body: {
          name,
          email,
          phone: phone.trim() || null,
          ...address,
          invoicePrefix,
          timeZoneId,
        },
      })
      setSaved(true)
      onSaved()
    } catch (err) {
      setError(errorMessage(err))
    } finally {
      setSaving(false)
    }
  }

  return (
    <form className="panel form" onSubmit={handleSubmit}>
      <h2>Business details</h2>
      <label>
        <span>Business name</span>
        <input value={name} onChange={e => setName(e.target.value)} required minLength={2} maxLength={200} />
      </label>
      <div className="row">
        <label className="grow">
          <span>Email</span>
          <input type="email" value={email} onChange={e => setEmail(e.target.value)} required maxLength={255} />
        </label>
        <label className="grow">
          <span>Phone (optional)</span>
          <input type="tel" value={phone} onChange={e => setPhone(e.target.value)} placeholder="+919876543210" />
        </label>
      </div>
      <AddressFields value={address} onChange={setAddress} />
      {error && <p className="error">{error}</p>}
      {saved && <p className="muted">Saved.</p>}
      <div className="actions">
        <button type="submit" disabled={saving}>
          {saving ? 'Saving…' : 'Save'}
        </button>
      </div>
    </form>
  )
}
