import { useState } from 'react'
import { Link } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import { hasAnyRole, Roles } from '../auth/roles'
import OrderStatusBadge from '../components/OrderStatusBadge'
import SalesTrendChart from '../components/SalesTrendChart'
import { firstOfMonth, formatDate, toDateInput } from '../lib/dates'
import { formatMoney } from '../lib/money'
import type {
  DailySales,
  MoneySummary,
  Order,
  OutstandingReportRow,
  Paged,
  Retailer,
  SalesReport,
  WorkSummary,
} from '../lib/types'
import { useFetch } from '../lib/useFetch'
import { useTenant } from '../lib/useTenant'

type Card = { label: string; value: string; to: string; alert?: boolean }

const listSize = 5

function greeting(now: Date) {
  const hour = now.getHours()
  return hour < 12 ? 'Good morning' : hour < 17 ? 'Good afternoon' : 'Good evening'
}

export default function DashboardPage() {
  const { session } = useAuth()
  const { tenant } = useTenant()
  const [now] = useState(() => new Date())
  const is = (...roles: string[]) => hasAnyRole(session?.roles, Roles.Administrator, ...roles)
  const canSeeMoney = is(Roles.AccountsStaff)
  const canSeeStock = is(Roles.DispatchStaff)

  const { data: work, error: workError } = useFetch<WorkSummary>('/dashboard/work')
  const { data: money, error: moneyError } = useFetch<MoneySummary>(canSeeMoney ? '/dashboard/money' : null)

  const cards: Card[] = []
  if (work && is(Roles.Approver))
    cards.push({ label: 'Waiting for approval', value: String(work.awaitingApproval), to: '/orders' })
  if (work && canSeeStock) {
    cards.push({ label: 'Waiting for dispatch', value: String(work.awaitingDispatch), to: '/orders' })
    cards.push({ label: 'Low on stock', value: String(work.lowStock), to: '/products', alert: work.lowStock > 0 })
  }
  if (money) {
    cards.push({ label: 'Outstanding', value: formatMoney(money.outstanding), to: '/reports' })
    cards.push({ label: 'Overdue', value: formatMoney(money.overdue), to: '/reports', alert: money.overdue > 0 })
    cards.push({ label: 'Sales this month', value: formatMoney(money.salesThisMonth), to: '/reports' })
  }

  const error = workError || moneyError

  return (
    <>
      <div className="page-header">
        <div>
          <h1>
            {greeting(now)}
            {tenant && `, ${tenant.name}`}
          </h1>
          <p className="subtitle">
            {now.toLocaleDateString('en-IN', { weekday: 'long', day: 'numeric', month: 'long' })}
          </p>
        </div>
      </div>
      {error && <p className="error">{error}</p>}

      {cards.length > 0 && (
        <div className="dashboard-cards">
          {cards.map(card => (
            <Link key={card.label} to={card.to} className="panel dashboard-card">
              <span className="muted">{card.label}</span>
              <strong className={card.alert ? 'alert-value' : undefined}>{card.value}</strong>
            </Link>
          ))}
        </div>
      )}

      {canSeeMoney && <SalesTrend />}

      <div className="dashboard-grid">
        <RecentOrders />
        {canSeeMoney && <TopOwing />}
        {canSeeMoney && <TopProducts />}
        {canSeeStock && work && <LowStock work={work} />}
      </div>
    </>
  )
}

function SalesTrend() {
  const { data: days } = useFetch<DailySales[]>('/dashboard/sales-trend')
  const total = days?.reduce((sum, d) => sum + d.amount, 0) ?? 0

  return (
    <section className="panel dashboard-panel">
      <div className="section-header">
        <h2>Sales, last 30 days</h2>
        <span className="spacer" />
        {days && <strong>{formatMoney(total)}</strong>}
      </div>
      {days && <SalesTrendChart days={days} />}
    </section>
  )
}

function RecentOrders() {
  const { data: orders } = useFetch<Paged<Order>>(`/orders?page=1&pageSize=${listSize}`)
  const { data: retailers } = useFetch<Paged<Retailer>>('/retailers?page=1&pageSize=100')
  const retailerName = (id: string) => retailers?.items.find(r => r.id === id)?.name ?? '—'

  return (
    <DashboardList title="Recent orders" to="/orders" empty="No orders yet." count={orders?.items.length}>
      {orders?.items.map(o => (
        <li key={o.id}>
          <div>
            <Link to={`/orders/${o.id}`}>{o.orderNumber}</Link>
            <div className="muted">
              {retailerName(o.retailerId)} · {formatDate(o.placedAtUtc)}
            </div>
          </div>
          <OrderStatusBadge status={o.status} />
          <span className="num">{formatMoney(o.total)}</span>
        </li>
      ))}
    </DashboardList>
  )
}

function TopOwing() {
  const { data } = useFetch<Paged<OutstandingReportRow>>(`/reports/outstanding?page=1&pageSize=${listSize}`)
  const owing = data?.items.filter(r => r.outstanding > 0)

  return (
    <DashboardList title="Owes you the most" to="/reports" empty="Nobody owes you anything." count={owing?.length}>
      {owing?.map(r => (
        <li key={r.retailerId}>
          <div>
            <Link to={`/retailers/${r.retailerId}`}>{r.name}</Link>
            <div className={r.overdue > 0 ? 'overdue-text' : 'muted'}>
              {r.overdue > 0 ? `${formatMoney(r.overdue)} overdue` : 'Nothing overdue'}
            </div>
          </div>
          <span className="num">{formatMoney(r.outstanding)}</span>
        </li>
      ))}
    </DashboardList>
  )
}

function TopProducts() {
  const [range] = useState(() => `from=${firstOfMonth()}&to=${toDateInput(new Date())}`)
  const { data } = useFetch<SalesReport>(`/reports/sales?${range}`)
  const top = data?.rows.slice(0, listSize)

  return (
    <DashboardList title="Top products this month" to="/reports" empty="No sales this month yet." count={top?.length}>
      {top?.map(p => (
        <li key={p.productId}>
          <div>
            {p.productName}
            <div className="muted">{p.quantity} sold</div>
          </div>
          <span className="num">{formatMoney(p.revenue)}</span>
        </li>
      ))}
    </DashboardList>
  )
}

function LowStock({ work }: { work: WorkSummary }) {
  return (
    <DashboardList
      title={`Low on stock (${work.lowStockAt} or fewer)`}
      to="/products"
      empty="Every product is well stocked."
      count={work.lowStockProducts.length}
    >
      {work.lowStockProducts.map(p => (
        <li key={p.productId}>
          <div>
            {p.name}
            <div className="muted">{p.sku}</div>
          </div>
          <span className={p.available > 0 ? 'num' : 'num overdue-text'}>{p.available} left</span>
        </li>
      ))}
    </DashboardList>
  )
}

type ListProps = { title: string; to: string; empty: string; count?: number; children: React.ReactNode }

function DashboardList({ title, to, empty, count, children }: ListProps) {
  return (
    <section className="panel dashboard-panel">
      <div className="section-header">
        <h2>{title}</h2>
        <span className="spacer" />
        <Link to={to}>View all</Link>
      </div>
      {count === 0 ? <p className="muted">{empty}</p> : <ul className="dashboard-list">{children}</ul>}
    </section>
  )
}
