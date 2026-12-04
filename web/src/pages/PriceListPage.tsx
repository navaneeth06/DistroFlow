import { useState, type FormEvent } from 'react'
import { useParams } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import { hasAnyRole, Roles } from '../auth/roles'
import BackLink from '../components/BackLink'
import { errorMessage, request } from '../lib/api'
import { formatMoney } from '../lib/money'
import type { Paged, PriceListDetails, Product } from '../lib/types'
import { plural } from '../lib/text'
import { useFetch } from '../lib/useFetch'

export default function PriceListPage() {
  const { id } = useParams()
  const { session } = useAuth()
  const isAdmin = hasAnyRole(session?.roles, Roles.Administrator)
  const { data, error, reload } = useFetch<PriceListDetails>(`/price-lists/${id}`)
  const [actionError, setActionError] = useState('')

  async function removePrice(productId: string) {
    setActionError('')
    try {
      await request(`/price-lists/${id}/items/${productId}`, { method: 'DELETE' })
      reload()
    } catch (err) {
      setActionError(errorMessage(err))
    }
  }

  if (error) return <p className="error">{error}</p>
  if (!data) return <p className="muted">Loading…</p>

  return (
    <>
      <div className="page-header">
        <div>
          <BackLink to="/price-lists">Back to price lists</BackLink>
          <h1>{data.name}</h1>
          <p className="subtitle">{plural(data.items.length, 'product')} priced</p>
        </div>
      </div>
      {isAdmin && <SetPriceForm priceListId={data.id} onSaved={reload} />}
      {actionError && <p className="error">{actionError}</p>}
      <div className="card">
        <table>
          <thead>
            <tr>
              <th>SKU</th>
              <th>Product</th>
              <th>Unit</th>
              <th className="num">Price</th>
              {isAdmin && <th />}
            </tr>
          </thead>
          <tbody>
            {data.items.map(item => (
              <tr key={item.productId}>
                <td className="code">{item.sku}</td>
                <td>{item.productName}</td>
                <td>{item.unit}</td>
                <td className="num">{formatMoney(item.price)}</td>
                {isAdmin && (
                  <td className="row-actions">
                    <button className="btn-sm danger" onClick={() => removePrice(item.productId)}>
                      Remove
                    </button>
                  </td>
                )}
              </tr>
            ))}
            {data.items.length === 0 && (
              <tr>
                <td colSpan={isAdmin ? 5 : 4} className="empty">
                  No prices yet. Products without a price here can't be ordered by retailers on this list.
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </div>
    </>
  )
}

// Saving a product that already has a price replaces it (the API's PUT is an upsert).
function SetPriceForm({ priceListId, onSaved }: { priceListId: string; onSaved: () => void }) {
  const { data: products } = useFetch<Paged<Product>>('/products?page=1&pageSize=100')
  const [productId, setProductId] = useState('')
  const [price, setPrice] = useState('')
  const [error, setError] = useState('')

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError('')
    try {
      await request(`/price-lists/${priceListId}/items/${productId}`, { method: 'PUT', body: { price: Number(price) } })
      setPrice('')
      onSaved()
    } catch (err) {
      setError(errorMessage(err))
    }
  }

  return (
    <form className="panel inline-form set-price" onSubmit={handleSubmit}>
      <select value={productId} onChange={e => setProductId(e.target.value)} required>
        <option value="">Choose a product…</option>
        {products?.items
          .filter(p => p.isActive)
          .map(p => (
            <option key={p.id} value={p.id}>
              {p.sku} · {p.name}
            </option>
          ))}
      </select>
      <input
        type="number"
        min="0.01"
        step="0.01"
        placeholder="Price"
        value={price}
        onChange={e => setPrice(e.target.value)}
        required
      />
      <button type="submit">Set price</button>
      {error && <span className="error">{error}</span>}
    </form>
  )
}
