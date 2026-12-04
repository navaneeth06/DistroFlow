import { useState, type FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router'
import BackLink from '../components/BackLink'
import { errorMessage, request } from '../lib/api'
import { estimateSubtotal, orderLines, type Quantities } from '../lib/cart'
import { formatMoney } from '../lib/money'
import { plural } from '../lib/text'
import type { Order, Paged, PriceListDetails, Retailer } from '../lib/types'
import { useFetch } from '../lib/useFetch'

export default function PlaceOrderPage() {
  const [params, setParams] = useSearchParams()
  const retailerId = params.get('retailerId') ?? ''
  const { data: retailers } = useFetch<Paged<Retailer>>('/retailers?page=1&pageSize=100')
  const retailer = retailers?.items.find(r => r.id === retailerId)

  return (
    <>
      <div className="page-header">
        <div>
          <BackLink to="/orders">Back to orders</BackLink>
          <h1>Place order</h1>
          <p className="subtitle">Prices and offers come from the retailer's price list.</p>
        </div>
      </div>

      <div className="panel section-first">
        <label className="retailer-picker">
          <span>Retailer</span>
          <select value={retailerId} onChange={e => setParams(e.target.value ? { retailerId: e.target.value } : {})}>
            <option value="">Choose a retailer…</option>
            {retailers?.items.map(r => (
              <option key={r.id} value={r.id}>
                {r.code} · {r.name}
              </option>
            ))}
          </select>
        </label>
        {retailer && (
          <p className="muted">
            Credit limit {formatMoney(retailer.creditLimit)} ·{' '}
            {retailer.paymentTermsDays === 0 ? 'Cash on delivery' : `${retailer.paymentTermsDays} days credit`}
          </p>
        )}
      </div>

      {/* key: picking another retailer starts a fresh, empty order. */}
      {retailer && <OrderForm key={retailer.id} retailer={retailer} />}
    </>
  )
}

function OrderForm({ retailer }: { retailer: Retailer }) {
  const { data: priceList, error: loadError } = useFetch<PriceListDetails>(`/price-lists/${retailer.priceListId}`)
  const [quantities, setQuantities] = useState<Quantities>({})
  const [placed, setPlaced] = useState<Order | null>(null)
  const [error, setError] = useState('')
  const [placing, setPlacing] = useState(false)

  const lines = orderLines(quantities)

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError('')
    setPlacing(true)
    try {
      setPlaced(await request<Order>('/orders', { method: 'POST', body: { retailerId: retailer.id, lines } }))
    } catch (err) {
      setError(errorMessage(err))
    } finally {
      setPlacing(false)
    }
  }

  if (placed) {
    return (
      <div className="panel confirmation">
        <h2>Order {placed.orderNumber} placed</h2>
        <dl className="totals">
          <dt>Subtotal</dt>
          <dd>{formatMoney(placed.subtotal)}</dd>
          {placed.discountTotal > 0 && (
            <>
              <dt>Discount</dt>
              <dd>−{formatMoney(placed.discountTotal)}</dd>
            </>
          )}
          <dt>Total</dt>
          <dd className="grand">{formatMoney(placed.total)}</dd>
        </dl>
        <div className="actions">
          <Link className="button" to={`/orders/${placed.id}`}>
            View order
          </Link>
          <button
            className="secondary"
            onClick={() => {
              setPlaced(null)
              setQuantities({})
            }}
          >
            Place another order for {retailer.name}
          </button>
        </div>
      </div>
    )
  }

  if (loadError) return <p className="error">{loadError}</p>
  if (!priceList) return <p className="muted">Loading products…</p>

  return (
    <form onSubmit={handleSubmit}>
      <div className="card">
        <table>
          <thead>
            <tr>
              <th>SKU</th>
              <th>Product</th>
              <th>Unit</th>
              <th className="num">Price</th>
              <th className="num">Quantity</th>
            </tr>
          </thead>
          <tbody>
            {priceList.items.map(item => (
              <tr key={item.productId}>
                <td className="code">{item.sku}</td>
                <td>{item.productName}</td>
                <td>{item.unit}</td>
                <td className="num">{formatMoney(item.price)}</td>
                <td className="num">
                  <input
                    className="qty"
                    type="number"
                    min="0"
                    max="100000"
                    step="1"
                    value={quantities[item.productId] ?? ''}
                    onChange={e => setQuantities(q => ({ ...q, [item.productId]: e.target.value }))}
                  />
                </td>
              </tr>
            ))}
            {priceList.items.length === 0 && (
              <tr>
                <td colSpan={5} className="empty">
                  No products are priced on this retailer's list yet.{' '}
                  <Link to={`/price-lists/${priceList.id}`}>Add prices</Link>
                </td>
              </tr>
            )}
          </tbody>
        </table>
        <div className="order-footer">
          <div>
            <div className="estimate">{formatMoney(estimateSubtotal(priceList.items, quantities))}</div>
            <div className="muted">Estimate before offers. The final total is worked out when you place the order.</div>
          </div>
          <button type="submit" disabled={placing || lines.length === 0}>
            {placing ? 'Placing…' : `Place order (${plural(lines.length, 'item')})`}
          </button>
        </div>
      </div>
      {error && <p className="alert">{error}</p>}
    </form>
  )
}
