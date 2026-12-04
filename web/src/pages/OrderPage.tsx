import { Link, useParams } from 'react-router'
import BackLink from '../components/BackLink'
import { formatDateTime } from '../lib/dates'
import { formatMoney } from '../lib/money'
import type { OrderDetails, Retailer } from '../lib/types'
import { useFetch } from '../lib/useFetch'

export default function OrderPage() {
  const { id } = useParams()
  const { data: order, error } = useFetch<OrderDetails>(`/orders/${id}`)
  const { data: retailer } = useFetch<Retailer>(order ? `/retailers/${order.retailerId}` : null)

  if (error) return <p className="error">{error}</p>
  if (!order) return <p className="muted">Loading…</p>

  return (
    <>
      <div className="page-header">
        <div>
          <BackLink to="/orders">Back to orders</BackLink>
          <h1>
            {order.orderNumber} <span className="badge ok">{order.status}</span>
          </h1>
          <p className="subtitle">
            {retailer ? <Link to={`/retailers/${retailer.id}`}>{retailer.name}</Link> : '…'} · placed{' '}
            {formatDateTime(order.placedAtUtc)}
          </p>
        </div>
      </div>

      <div className="card">
        <table>
          <thead>
            <tr>
              <th>SKU</th>
              <th>Product</th>
              <th className="num">Qty</th>
              <th className="num">Free</th>
              <th className="num">Unit price</th>
              <th className="num">Discount</th>
              <th className="num">Line total</th>
            </tr>
          </thead>
          <tbody>
            {order.lines.map(line => (
              <tr key={line.productId}>
                <td className="code">{line.sku}</td>
                <td>{line.productName}</td>
                <td className="num">
                  {line.quantity} {line.unit}
                </td>
                <td className="num">{line.freeQuantity > 0 ? `+${line.freeQuantity}` : '—'}</td>
                <td className="num">{formatMoney(line.unitPrice)}</td>
                <td className="num">{line.discountAmount > 0 ? `−${formatMoney(line.discountAmount)}` : '—'}</td>
                <td className="num">{formatMoney(line.lineTotal)}</td>
              </tr>
            ))}
          </tbody>
        </table>
        <div className="order-summary">
          <dl className="totals">
            <dt>Subtotal</dt>
            <dd>{formatMoney(order.subtotal)}</dd>
            <dt>Discount</dt>
            <dd>{order.discountTotal > 0 ? `−${formatMoney(order.discountTotal)}` : '—'}</dd>
            <dt>Total</dt>
            <dd className="grand">{formatMoney(order.total)}</dd>
          </dl>
        </div>
      </div>
      <p className="muted hint-below">Prices are a snapshot from when the order was placed; later price changes don't affect it.</p>
    </>
  )
}
