import { useState, type FormEvent } from 'react'
import { errorMessage, request } from '../lib/api'
import type { Product } from '../lib/types'

// Set after a stock count. Reserved units belong to placed orders and change only when orders do.
export default function StockPanel({ product: initial }: { product: Product }) {
  const [product, setProduct] = useState(initial)
  const [onHand, setOnHand] = useState(String(initial.stockOnHand))
  const [error, setError] = useState('')
  const [saving, setSaving] = useState(false)

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError('')
    setSaving(true)
    try {
      setProduct(
        await request<Product>(`/products/${product.id}/stock`, {
          method: 'PUT',
          body: { stockOnHand: Number(onHand) },
        }),
      )
    } catch (err) {
      setError(errorMessage(err))
    } finally {
      setSaving(false)
    }
  }

  return (
    <form className="panel form stock-panel" onSubmit={handleSubmit}>
      <h2>Stock</h2>
      <p className="muted">
        {product.stockAvailable} available · {product.stockReserved} reserved for placed orders
      </p>
      <div className="row">
        <label>
          <span>On hand</span>
          <input
            type="number"
            min={product.stockReserved}
            max="10000000"
            step="1"
            value={onHand}
            onChange={e => setOnHand(e.target.value)}
            required
          />
        </label>
      </div>
      {error && <p className="error">{error}</p>}
      <div className="actions">
        <button type="submit" disabled={saving}>
          {saving ? 'Saving…' : 'Update stock'}
        </button>
      </div>
    </form>
  )
}
