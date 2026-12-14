import { Link } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import { hasAnyRole, Roles } from '../auth/roles'
import { formatMoney } from '../lib/money'
import type { MoneySummary, WorkSummary } from '../lib/types'
import { useFetch } from '../lib/useFetch'

type Card = { label: string; value: string; to: string; alert?: boolean }

export default function DashboardPage() {
  const { session } = useAuth()
  const is = (...roles: string[]) => hasAnyRole(session?.roles, Roles.Administrator, ...roles)
  const canSeeMoney = is(Roles.AccountsStaff)

  const { data: work, error: workError } = useFetch<WorkSummary>('/dashboard/work')
  const { data: money, error: moneyError } = useFetch<MoneySummary>(canSeeMoney ? '/dashboard/money' : null)

  const cards: Card[] = []
  if (work && is(Roles.Approver))
    cards.push({ label: 'Orders waiting for approval', value: String(work.awaitingApproval), to: '/orders' })
  if (work && is(Roles.DispatchStaff)) {
    cards.push({ label: 'Orders waiting for dispatch', value: String(work.awaitingDispatch), to: '/orders' })
    cards.push({
      label: `Products with ${work.lowStockAt} or fewer available`,
      value: String(work.lowStock),
      to: '/products',
      alert: work.lowStock > 0,
    })
  }
  if (money) {
    cards.push({ label: 'Outstanding', value: formatMoney(money.outstanding), to: '/reports' })
    cards.push({ label: 'Overdue', value: formatMoney(money.overdue), to: '/reports', alert: money.overdue > 0 })
    cards.push({ label: 'Sales this month', value: formatMoney(money.salesThisMonth), to: '/reports' })
  }

  const error = workError || moneyError
  const loading = !work || (canSeeMoney && !money)

  return (
    <>
      <div className="page-header">
        <div>
          <h1>Dashboard</h1>
          <p className="subtitle">What needs your attention today</p>
        </div>
      </div>
      {error && <p className="error">{error}</p>}
      {!error && loading && <p className="muted">Loading…</p>}
      {!loading && cards.length === 0 && <p className="muted">Nothing waiting on you here.</p>}
      <div className="dashboard-cards">
        {cards.map(card => (
          <Link key={card.label} to={card.to} className="panel dashboard-card">
            <span className="muted">{card.label}</span>
            <strong className={card.alert ? 'alert-value' : undefined}>{card.value}</strong>
          </Link>
        ))}
      </div>
    </>
  )
}
