import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import BackLink from '../components/BackLink'
import { errorMessage, request } from '../lib/api'
import type { Paged, PriceList, Retailer } from '../lib/types'
import { useFetch } from '../lib/useFetch'

type RetailerInput = {
  code: string
  name: string
  phone: string
  email: string
  address: string
  priceListId: string
  paymentTermsDays: string
}

const empty: RetailerInput = {
  code: '',
  name: '',
  phone: '+91',
  email: '',
  address: '',
  priceListId: '',
  paymentTermsDays: '0',
}

export default function RetailerFormPage() {
  const { id } = useParams()
  const { data, error } = useFetch<Retailer>(id ? `/retailers/${id}` : null)

  if (error) return <p className="error">{error}</p>
  if (id && !data) return <p className="muted">Loading…</p>

  const initial = data
    ? {
        code: data.code,
        name: data.name,
        phone: data.phone,
        email: data.email ?? '',
        address: data.address ?? '',
        priceListId: data.priceListId,
        paymentTermsDays: String(data.paymentTermsDays),
      }
    : empty
  return <RetailerForm id={id} initial={initial} />
}

function RetailerForm({ id, initial }: { id?: string; initial: RetailerInput }) {
  const navigate = useNavigate()
  const { data: priceLists } = useFetch<Paged<PriceList>>('/price-lists?page=1&pageSize=100')
  const [form, setForm] = useState(initial)
  const [error, setError] = useState('')
  const [saving, setSaving] = useState(false)

  function update(field: keyof RetailerInput, value: string) {
    setForm(f => ({ ...f, [field]: value }))
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError('')
    setSaving(true)
    try {
      const body = {
        ...form,
        email: form.email.trim() || null,
        address: form.address.trim() || null,
        paymentTermsDays: Number(form.paymentTermsDays),
      }
      const saved = await request<Retailer>(id ? `/retailers/${id}` : '/retailers', {
        method: id ? 'PUT' : 'POST',
        body,
      })
      navigate(`/retailers/${saved.id}`)
    } catch (err) {
      setError(errorMessage(err))
      setSaving(false)
    }
  }

  return (
    <>
      <div className="page-header">
        <div>
          <BackLink to={id ? `/retailers/${id}` : '/retailers'}>
            {id ? 'Back to retailer' : 'Back to retailers'}
          </BackLink>
          <h1>{id ? 'Edit retailer' : 'New retailer'}</h1>
        </div>
      </div>
      <form className="panel form" onSubmit={handleSubmit}>
        <div className="row">
          <label>
            <span>Code</span>
            <input value={form.code} onChange={e => update('code', e.target.value)} required maxLength={20} />
          </label>
          <label className="grow">
            <span>Shop name</span>
            <input value={form.name} onChange={e => update('name', e.target.value)} required maxLength={200} />
          </label>
        </div>
        <div className="row">
          <label>
            <span>Phone</span>
            <input
              type="tel"
              value={form.phone}
              onChange={e => update('phone', e.target.value)}
              required
              placeholder="+919876543210"
            />
          </label>
          <label className="grow">
            <span>Email (optional)</span>
            <input type="email" value={form.email} onChange={e => update('email', e.target.value)} maxLength={256} />
          </label>
        </div>
        <label>
          <span>Address (optional)</span>
          <input value={form.address} onChange={e => update('address', e.target.value)} maxLength={500} />
        </label>
        <div className="row">
          <label className="grow">
            <span>Price list</span>
            <select value={form.priceListId} onChange={e => update('priceListId', e.target.value)} required>
              <option value="">Choose a price list…</option>
              {priceLists?.items.map(p => (
                <option key={p.id} value={p.id}>
                  {p.name}
                </option>
              ))}
            </select>
          </label>
          <label>
            <span>Payment terms (days)</span>
            <input
              type="number"
              min="0"
              max="365"
              value={form.paymentTermsDays}
              onChange={e => update('paymentTermsDays', e.target.value)}
              required
            />
          </label>
        </div>
        {!id && <p className="muted hint">The credit limit starts at ₹0. An Approver or Administrator sets it.</p>}
        {error && <p className="error">{error}</p>}
        <div className="actions">
          <button type="submit" disabled={saving}>
            {saving ? 'Saving…' : 'Save'}
          </button>
          <Link to={id ? `/retailers/${id}` : '/retailers'}>Cancel</Link>
        </div>
      </form>
    </>
  )
}
