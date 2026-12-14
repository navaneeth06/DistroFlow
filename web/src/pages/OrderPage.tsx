import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import { hasAnyRole, Roles } from '../auth/roles'
import BackLink from '../components/BackLink'
import OrderStatusBadge from '../components/OrderStatusBadge'
import { errorMessage, request } from '../lib/api'
import { formatDateTime } from '../lib/dates'
import { formatMoney } from '../lib/money'
import type { OrderDetails, OrderStatus, Retailer } from '../lib/types'
import { useConfirm } from '../lib/useConfirm'
import { useFetch } from '../lib/useFetch'

// Mirrors the allowed moves and roles on the API, only to decide which buttons to show.
const actions: { path: string; label: string; from: OrderStatus[]; roles: string[]; confirm?: string }[] = [
  { path: 'approve', label: 'Approve', from: ['Placed'], roles: [Roles.Administrator, Roles.Approver] },
  {
    path: 'dispatch',
    label: 'Mark dispatched',
    from: ['Approved'],
    roles: [Roles.Administrator, Roles.DispatchStaff],
    confirm: "Mark this order as dispatched? Stock is taken out and the invoice is issued. This can't be undone.",
  },
  {
    path: 'deliver',
    label: 'Mark delivered',
    from: ['Dispatched'],
    roles: [Roles.Administrator, Roles.DispatchStaff],
    confirm: "Mark this order as delivered? This can't be undone.",
  },
  {
    path: 'cancel',
    label: 'Cancel order',
    from: ['Placed', 'Approved'],
    roles: [Roles.Administrator, Roles.Approver],
    confirm: 'Cancel this order? Its stock goes back on sale.',
  },
]

export default function OrderPage() {
  const { id } = useParams()
  const { session } = useAuth()
  const { data: order, error, reload } = useFetch<OrderDetails>(`/orders/${id}`)
  const { data: retailer } = useFetch<Retailer>(order ? `/retailers/${order.retailerId}` : null)
  const [actionError, setActionError] = useState('')
  const [busy, setBusy] = useState(false)
  const { confirm, dialog } = useConfirm()

  async function run(path: string, confirmText?: string) {
    if (confirmText && !(await confirm(confirmText))) return
    setActionError('')
    setBusy(true)
    try {
      await request(`/orders/${id}/${path}`, { method: 'POST' })
      reload()
    } catch (err) {
      setActionError(errorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  if (error) return <p className="error">{error}</p>
  if (!order) return <p className="muted">Loading…</p>

  return (
    <>
      {dialog}
      <div className="page-header">
        <div>
          <BackLink to="/orders">Back to orders</BackLink>
          <h1>
            {order.orderNumber} <OrderStatusBadge status={order.status} />
          </h1>
          <p className="subtitle">
            {retailer ? <Link to={`/retailers/${retailer.id}`}>{retailer.name}</Link> : '…'} · placed{' '}
            {formatDateTime(order.placedAtUtc)}
          </p>
        </div>
        <span className="spacer" />
        {actions
          .filter(a => a.from.includes(order.status) && hasAnyRole(session?.roles, ...a.roles))
          .map(a => (
            <button
              key={a.path}
              className={a.path === 'cancel' ? 'secondary danger-text' : undefined}
              disabled={busy}
              onClick={() => run(a.path, a.confirm)}
            >
              {a.label}
            </button>
          ))}
      </div>
      {actionError && <p className="error">{actionError}</p>}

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
