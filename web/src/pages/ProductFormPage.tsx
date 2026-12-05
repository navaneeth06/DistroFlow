import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import BackLink from '../components/BackLink'
import ImageUploadPanel from '../components/ImageUploadPanel'
import ProductThumb from '../components/ProductThumb'
import StockPanel from '../components/StockPanel'
import { errorMessage, request } from '../lib/api'
import type { Product } from '../lib/types'
import { units } from '../lib/units'
import { useFetch } from '../lib/useFetch'

type ProductInput = {
  sku: string
  name: string
  description: string
  unit: string
  brand: string
  category: string
}

const empty: ProductInput = { sku: '', name: '', description: '', unit: 'PCS', brand: '', category: '' }

export default function ProductFormPage() {
  const { id } = useParams()
  const { data, error } = useFetch<Product>(id ? `/products/${id}` : null)

  if (error) return <p className="error">{error}</p>
  if (id && !data) return <p className="muted">Loading…</p>

  // Render the form only once the product is loaded, so its fields start filled in.
  const initial = data
    ? {
        sku: data.sku,
        name: data.name,
        description: data.description ?? '',
        unit: data.unit,
        brand: data.brand ?? '',
        category: data.category ?? '',
      }
    : empty
  return (
    <>
      <ProductForm id={id} initial={initial} />
      {data && <StockPanel product={data} />}
      {data && (
        <ImageUploadPanel
          title="Photo"
          hint="JPEG, PNG or WebP, up to 1 MB. Shops see it when they order."
          path={`/products/${data.id}/image`}
          urlField="imageUrl"
          imageUrl={data.imageUrl}
          preview={url => <ProductThumb name={data.name} imageUrl={url} size="lg" />}
        />
      )}
    </>
  )
}

function ProductForm({ id, initial }: { id?: string; initial: ProductInput }) {
  const navigate = useNavigate()
  const [form, setForm] = useState(initial)
  const [error, setError] = useState('')
  const [saving, setSaving] = useState(false)

  function update(field: keyof ProductInput, value: string) {
    setForm(f => ({ ...f, [field]: value }))
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError('')
    setSaving(true)
    try {
      const body = { ...form, description: form.description.trim() || null }
      await request(id ? `/products/${id}` : '/products', { method: id ? 'PUT' : 'POST', body })
      navigate('/products')
    } catch (err) {
      setError(errorMessage(err))
      setSaving(false)
    }
  }

  return (
    <>
      <div className="page-header">
        <div>
          <BackLink to="/products">Back to products</BackLink>
          <h1>{id ? 'Edit product' : 'New product'}</h1>
          {!id && <p className="subtitle">You can add a photo after saving.</p>}
        </div>
      </div>
      <form className="panel form" onSubmit={handleSubmit}>
        <label>
          <span>SKU</span>
          <input value={form.sku} onChange={e => update('sku', e.target.value)} required maxLength={50} />
        </label>
        <label>
          <span>Name</span>
          <input value={form.name} onChange={e => update('name', e.target.value)} required maxLength={200} />
        </label>
        <label>
          <span>Description (optional)</span>
          <input value={form.description} onChange={e => update('description', e.target.value)} maxLength={1000} />
        </label>
        <div className="row">
          <label className="grow">
            <span>Brand (optional)</span>
            <input value={form.brand} onChange={e => update('brand', e.target.value)} maxLength={100} />
          </label>
          <label className="grow">
            <span>Category (optional)</span>
            <input value={form.category} onChange={e => update('category', e.target.value)} maxLength={100} />
          </label>
        </div>
        <label>
          <span>Unit</span>
          <select value={form.unit} onChange={e => update('unit', e.target.value)}>
            {units.map(u => (
              <option key={u.code} value={u.code}>
                {u.label}
              </option>
            ))}
          </select>
        </label>
        {error && <p className="error">{error}</p>}
        <div className="actions">
          <button type="submit" disabled={saving}>
            {saving ? 'Saving…' : 'Save'}
          </button>
          <Link to="/products">Cancel</Link>
        </div>
      </form>
    </>
  )
}
