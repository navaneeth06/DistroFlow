import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import BackLink from '../components/BackLink'
import OrderBuilder from '../components/catalogue/OrderBuilder'
import RetailerPicker from '../components/RetailerPicker'
import { errorMessage, request } from '../lib/api'
import { cartLines } from '../lib/cart'
import { formatMoney } from '../lib/money'
import type { Order, Retailer } from '../lib/types'
import { useCart } from '../lib/useCart'
import { useFetch } from '../lib/useFetch'

export default function PlaceOrderPage() {
  const [params, setParams] = useSearchParams()
  const retailerId = params.get('retailerId')
  const { data, error } = useFetch<Retailer>(retailerId ? `/retailers/${retailerId}` : null)
  // Ignore the previous retailer while the next one loads.
  const retailer = data?.id === retailerId ? data : null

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
        {retailer ? (
          <div className="chosen-retailer">
            <div>
              <div className="chosen-retailer-name">
                <span className="code">{retailer.code}</span> {retailer.name}
              </div>
              <p className="muted">
                Credit limit {formatMoney(retailer.creditLimit)} ·{' '}
                {retailer.paymentTermsDays === 0 ? 'Cash on delivery' : `${retailer.paymentTermsDays} days credit`}
              </p>
            </div>
            <button type="button" className="secondary" onClick={() => setParams({})}>
              Change retailer
            </button>
          </div>
        ) : (
          <label className="retailer-picker">
            <span>Retailer</span>
            <RetailerPicker onSelect={r => setParams({ retailerId: r.id })} />
          </label>
        )}
        {error && <p className="error">{error}</p>}
      </div>

      {/* key: another retailer means another price list, so start with an empty cart. */}
      {retailer && <StaffOrder key={retailer.id} retailer={retailer} />}
    </>
  )
}

function StaffOrder({ retailer }: { retailer: Retailer }) {
  const [cart, setCart] = useCart()
  const [placed, setPlaced] = useState<Order | null>(null)
  const [error, setError] = useState('')
  const [placing, setPlacing] = useState(false)

  async function placeOrder() {
    setError('')
    setPlacing(true)
    try {
      const body = { retailerId: retailer.id, lines: cartLines(cart) }
      setPlaced(await request<Order>('/orders', { method: 'POST', body }))
      setCart({})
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
          <button className="secondary" onClick={() => setPlaced(null)}>
            Place another order for {retailer.name}
          </button>
        </div>
      </div>
    )
  }

  return (
    <OrderBuilder
      productsPath={`/retailers/${retailer.id}/catalogue`}
      facetsPath={`/retailers/${retailer.id}/catalogue/facets`}
      cart={cart}
      onCartChange={setCart}
      onPlace={placeOrder}
      placing={placing}
      error={error}
    />
  )
}
