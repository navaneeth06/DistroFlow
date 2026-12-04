import { useEffect, useState, type ReactNode } from 'react'
import { useParams } from 'react-router'
import { ApiError, errorMessage, request } from '../lib/api'
import { estimateSubtotal, orderLines, type Quantities } from '../lib/cart'
import { formatMoney } from '../lib/money'
import { describeOffer, type Offer } from '../lib/offers'
import { plural } from '../lib/text'
import type { Order, Paged } from '../lib/types'
import { useFetch } from '../lib/useFetch'

type ShopSession = { accessToken: string; retailerName: string; distributorName: string }

type ShopProduct = {
  productId: string
  sku: string
  name: string
  description: string | null
  unit: string
  price: number
  offers: Offer[]
}

// Retailers have no login: the link itself is exchanged for a short-lived, retailer-only token.
export default function ShopPage() {
  const { token } = useParams()
  const [session, setSession] = useState<ShopSession | null>(null)
  const [error, setError] = useState<{ invalidLink: boolean; message: string } | null>(null)

  useEffect(() => {
    let current = true
    request<ShopSession>('/shop/session', { method: 'POST', body: { token } })
      .then(result => current && setSession(result))
      .catch(err => {
        if (current) setError({ invalidLink: err instanceof ApiError && err.status === 401, message: errorMessage(err) })
      })
    return () => {
      current = false
    }
  }, [token])

  if (error?.invalidLink) {
    return (
      <ShopFrame>
        <div className="panel shop-message">
          <h1>This ordering link isn't valid any more</h1>
          <p className="muted">It may have been replaced or switched off. Ask your distributor to send you a new link.</p>
        </div>
      </ShopFrame>
    )
  }
  if (error) {
    return (
      <ShopFrame>
        <p className="alert">{error.message}</p>
      </ShopFrame>
    )
  }
  if (!session) {
    return (
      <ShopFrame>
        <p className="muted">Opening your order page…</p>
      </ShopFrame>
    )
  }

  return (
    <ShopFrame distributor={session.distributorName}>
      <Shop session={session} />
    </ShopFrame>
  )
}

function ShopFrame({ distributor, children }: { distributor?: string; children: ReactNode }) {
  return (
    <div className="shop">
      <header className="shop-header">
        <span className="shop-distributor">{distributor ?? ''}</span>
        <span className="shop-powered">
          Ordering by <img src="/logo.png" alt="DistroFlow" />
        </span>
      </header>
      <main className="shop-main">{children}</main>
    </div>
  )
}

function Shop({ session }: { session: ShopSession }) {
  // Paged on the API; search and paging in the shop UI come with the cart.
  const { data: page, error } = useFetch<Paged<ShopProduct>>('/shop/products?page=1&pageSize=100', session.accessToken)
  const products = page?.items
  const [quantities, setQuantities] = useState<Quantities>({})
  const [placed, setPlaced] = useState<Order | null>(null)
  const [orderError, setOrderError] = useState('')
  const [placing, setPlacing] = useState(false)

  const lines = orderLines(quantities)

  function setQuantity(productId: string, value: string) {
    setQuantities(q => ({ ...q, [productId]: value }))
  }

  function step(productId: string, by: number) {
    const next = Math.max(0, (Number(quantities[productId]) || 0) + by)
    setQuantity(productId, next === 0 ? '' : String(next))
  }

  async function placeOrder() {
    setOrderError('')
    setPlacing(true)
    try {
      setPlaced(await request<Order>('/shop/orders', { method: 'POST', body: { lines }, token: session.accessToken }))
      setQuantities({})
    } catch (err) {
      setOrderError(
        err instanceof ApiError && err.status === 401
          ? 'Your session has ended. Reload the page to continue.'
          : errorMessage(err),
      )
    } finally {
      setPlacing(false)
    }
  }

  if (placed) {
    return (
      <div className="panel shop-message">
        <p className="muted">Thank you, {session.retailerName}</p>
        <h1>Order {placed.orderNumber} placed</h1>
        <p>
          Total <strong>{formatMoney(placed.total)}</strong>. {session.distributorName} has received your order.
        </p>
        <button className="secondary" onClick={() => setPlaced(null)}>
          Place another order
        </button>
      </div>
    )
  }

  return (
    <>
      <div className="shop-greeting">
        <h1>Hello, {session.retailerName}</h1>
        <p className="muted">Choose quantities and place your order. Offers are applied automatically.</p>
      </div>

      {error && <p className="alert">{error}</p>}
      {!products && !error && <p className="muted">Loading products…</p>}
      {products?.length === 0 && <p className="muted">No products are available to order right now.</p>}

      <ul className="shop-list">
        {products?.map(p => (
          <li key={p.productId} className="shop-item">
            <div className="shop-item-info">
              <div className="shop-item-name">{p.name}</div>
              <div className="muted shop-item-meta">
                {p.sku} · {formatMoney(p.price)} per {p.unit}
              </div>
              {p.offers.map(offer => (
                <span key={offer.name} className="offer">
                  {describeOffer(offer)}
                </span>
              ))}
            </div>
            <div className="stepper">
              <button type="button" className="secondary" onClick={() => step(p.productId, -1)} aria-label="Less">
                −
              </button>
              <input
                type="number"
                min="0"
                max="100000"
                inputMode="numeric"
                aria-label={`Quantity of ${p.name}`}
                value={quantities[p.productId] ?? ''}
                onChange={e => setQuantity(p.productId, e.target.value)}
              />
              <button type="button" className="secondary" onClick={() => step(p.productId, 1)} aria-label="More">
                +
              </button>
            </div>
          </li>
        ))}
      </ul>

      {orderError && <p className="alert">{orderError}</p>}

      <div className="shop-bar">
        <div>
          <div className="estimate">{formatMoney(estimateSubtotal(products ?? [], quantities))}</div>
          <div className="muted">{plural(lines.length, 'item')} · before offers</div>
        </div>
        <button onClick={placeOrder} disabled={placing || lines.length === 0}>
          {placing ? 'Placing…' : 'Place order'}
        </button>
      </div>
    </>
  )
}
