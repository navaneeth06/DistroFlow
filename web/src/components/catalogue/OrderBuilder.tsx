import { useState } from 'react'
import { cartSubtotal, withQuantity, type Cart, type CartItem } from '../../lib/cart'
import { formatMoney } from '../../lib/money'
import { plural } from '../../lib/text'
import type { CatalogueProduct } from '../../lib/types'
import Catalogue from './Catalogue'
import CartReview from './CartReview'

type Props = {
  productsPath: string
  facetsPath: string
  token?: string
  cart: Cart
  onCartChange: (cart: Cart) => void
  onPlace: () => void
  placing: boolean
  error: string
}

// Browse and fill the cart, then review and place. Shared by the retailer shop and staff Place order.
export default function OrderBuilder({ productsPath, facetsPath, token, cart, onCartChange, onPlace, placing, error }: Props) {
  const [reviewing, setReviewing] = useState(false)
  const count = Object.keys(cart).length

  function changeQuantity(product: CatalogueProduct | CartItem, quantity: number) {
    const next = withQuantity(cart, product, quantity)
    onCartChange(next)
    if (Object.keys(next).length === 0) setReviewing(false)
  }

  function showReview(show: boolean) {
    setReviewing(show)
    window.scrollTo(0, 0)
  }

  return (
    <>
      {reviewing && count > 0 && (
        <CartReview
          cart={cart}
          onQuantityChange={changeQuantity}
          onBack={() => showReview(false)}
          onPlace={onPlace}
          placing={placing}
          error={error}
        />
      )}

      {/* Hidden, not removed, so search and filters are still there after the review. */}
      <div hidden={reviewing && count > 0}>
        <Catalogue
          productsPath={productsPath}
          facetsPath={facetsPath}
          token={token}
          cart={cart}
          onQuantityChange={changeQuantity}
        />
        {count > 0 && (
          <div className="cart-bar">
            <div>
              <div className="estimate">{formatMoney(cartSubtotal(cart))}</div>
              <div className="muted">{plural(count, 'item')} · before offers</div>
            </div>
            <button type="button" onClick={() => showReview(true)}>
              Review order
            </button>
          </div>
        )}
      </div>
    </>
  )
}
