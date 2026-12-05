import { useEffect, useState, type ReactNode } from 'react'
import { useParams } from 'react-router'
import OrderBuilder from '../components/catalogue/OrderBuilder'
import { ApiError, errorMessage, request } from '../lib/api'
import { cartLines } from '../lib/cart'
import { formatMoney } from '../lib/money'
import type { Order } from '../lib/types'
import { useCart } from '../lib/useCart'

type ShopSession = {
  accessToken: string
  retailerId: string
  retailerName: string
  distributorName: string
  distributorLogoUrl: string | null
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
    <ShopFrame distributor={session.distributorName} logoUrl={session.distributorLogoUrl}>
      <Shop session={session} />
    </ShopFrame>
  )
}

type ShopFrameProps = { distributor?: string; logoUrl?: string | null; children: ReactNode }

function ShopFrame({ distributor, logoUrl, children }: ShopFrameProps) {
  return (
    <div className="shop">
      <header className="shop-header">
        <span className="shop-distributor">
          {logoUrl ? <img src={logoUrl} alt={distributor} /> : (distributor ?? '')}
        </span>
        <span className="shop-powered">
          Ordering by <img src="/logo.png" alt="DistroFlow" />
        </span>
      </header>
      <main className="shop-main">{children}</main>
    </div>
  )
}

function Shop({ session }: { session: ShopSession }) {
  // Saved per retailer, so a half-filled cart survives closing the tab. Not keyed by the link token: that is a secret.
  const [cart, setCart] = useCart(`distroflow.cart.${session.retailerId}`)
  const [placed, setPlaced] = useState<Order | null>(null)
  const [error, setError] = useState('')
  const [placing, setPlacing] = useState(false)

  async function placeOrder() {
    setError('')
    setPlacing(true)
    try {
      const body = { lines: cartLines(cart) }
      setPlaced(await request<Order>('/shop/orders', { method: 'POST', body, token: session.accessToken }))
      setCart({})
    } catch (err) {
      setError(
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
        <p className="muted">Add what you need to the cart, then review and place your order. Offers apply automatically.</p>
      </div>
      <OrderBuilder
        productsPath="/shop/products"
        facetsPath="/shop/facets"
        token={session.accessToken}
        cart={cart}
        onCartChange={setCart}
        onPlace={placeOrder}
        placing={placing}
        error={error}
      />
    </>
  )
}
