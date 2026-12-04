import { cartSubtotal, type Cart, type CartItem } from '../../lib/cart'
import { formatMoney } from '../../lib/money'
import ProductThumb from '../ProductThumb'
import QuantityStepper from './QuantityStepper'

type Props = {
  cart: Cart
  onQuantityChange: (item: CartItem, quantity: number) => void
  onBack: () => void
  onPlace: () => void
  placing: boolean
  error: string
}

export default function CartReview({ cart, onQuantityChange, onBack, onPlace, placing, error }: Props) {
  const items = Object.values(cart)

  return (
    <section className="panel cart-review">
      <h2>Review your order</h2>
      <ul className="cart-lines">
        {items.map(item => (
          <li key={item.productId} className="cart-line">
            <ProductThumb name={item.name} imageUrl={item.imageUrl} />
            <div className="cart-line-info">
              <div className="catalogue-item-name">{item.name}</div>
              <div className="muted catalogue-item-meta">
                {formatMoney(item.price)} / {item.unit}
              </div>
            </div>
            <button type="button" className="btn-sm danger cart-line-remove" onClick={() => onQuantityChange(item, 0)}>
              Remove
            </button>
            <div className="cart-line-qty">
              <QuantityStepper label={item.name} value={item.quantity} onChange={q => onQuantityChange(item, q)} />
              <div className="cart-line-total">{formatMoney((Math.round(item.price * 100) * item.quantity) / 100)}</div>
            </div>
          </li>
        ))}
      </ul>
      <div className="cart-summary">
        <div>
          <div className="estimate">{formatMoney(cartSubtotal(cart))}</div>
          <div className="muted">Before offers. The final total is worked out when the order is placed.</div>
        </div>
      </div>
      {error && <p className="alert">{error}</p>}
      <div className="actions">
        <button type="button" onClick={onPlace} disabled={placing}>
          {placing ? 'Placing…' : 'Place order'}
        </button>
        <button type="button" className="secondary" onClick={onBack} disabled={placing}>
          Add more products
        </button>
      </div>
    </section>
  )
}
