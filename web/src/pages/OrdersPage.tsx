import { Link, useSearchParams } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import { hasAnyRole, Roles } from '../auth/roles'
import OrderStatusBadge from '../components/OrderStatusBadge'
import Pager from '../components/Pager'
import { formatDateTime } from '../lib/dates'
import { formatMoney } from '../lib/money'
import { plural } from '../lib/text'
import type { Order, Paged, Retailer } from '../lib/types'
import { useFetch } from '../lib/useFetch'

const pageSize = 20

export default function OrdersPage() {
  const { session } = useAuth()
  const canTakeOrders = hasAnyRole(session?.roles, Roles.Administrator, Roles.SalesStaff)
  const [params, setParams] = useSearchParams()
  const page = Math.max(1, Number(params.get('page')) || 1)
  const { data, error } = useFetch<Paged<Order>>(`/orders?page=${page}&pageSize=${pageSize}`)
  const { data: retailers } = useFetch<Paged<Retailer>>('/retailers?page=1&pageSize=100')

  const retailerName = (id: string) => retailers?.items.find(r => r.id === id)?.name ?? '—'

  return (
    <>
      <div className="page-header">
        <div>
          <h1>Orders</h1>
          <p className="subtitle">{data ? `${plural(data.totalCount, 'order')}, newest first` : 'Newest first'}</p>
        </div>
        <span className="spacer" />
        {canTakeOrders && (
          <Link className="button" to="/orders/new">
            Place order
          </Link>
        )}
      </div>
      {error && <p className="error">{error}</p>}
      {data && (
        <div className="card">
          <table>
            <thead>
              <tr>
                <th>Order</th>
                <th>Retailer</th>
                <th>Placed</th>
                <th>Status</th>
                <th className="num">Total</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {data.items.map(o => (
                <tr key={o.id}>
                  <td>
                    <Link className="code-link" to={`/orders/${o.id}`}>
                      {o.orderNumber}
                    </Link>
                  </td>
                  <td>{retailerName(o.retailerId)}</td>
                  <td className="muted">{formatDateTime(o.placedAtUtc)}</td>
                  <td>
                    <OrderStatusBadge status={o.status} />
                  </td>
                  <td className="num">{formatMoney(o.total)}</td>
                  <td className="row-actions">
                    <Link className="btn-sm" to={`/orders/${o.id}`}>
                      View
                    </Link>
                  </td>
                </tr>
              ))}
              {data.items.length === 0 && (
                <tr>
                  <td colSpan={6} className="empty">
                    No orders yet.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
          <Pager
            page={data.page}
            pageSize={data.pageSize}
            totalCount={data.totalCount}
            onChange={next => setParams({ page: String(next) })}
          />
        </div>
      )}
    </>
  )
}
