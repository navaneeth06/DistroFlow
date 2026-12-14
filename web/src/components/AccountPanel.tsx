import { Link } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import { hasAnyRole, Roles } from '../auth/roles'
import RecordPaymentForm from './RecordPaymentForm'
import { formatDate, formatDay } from '../lib/dates'
import { formatMoney } from '../lib/money'
import type { Invoice, Paged, Payment, RetailerBalance } from '../lib/types'
import { useFetch } from '../lib/useFetch'

// What the retailer owes, with the latest invoices and payments behind the figure.
export default function AccountPanel({ retailerId }: { retailerId: string }) {
  const { session } = useAuth()
  const canRecordPayment = hasAnyRole(session?.roles, Roles.Administrator, Roles.AccountsStaff)
  const { data: balance, reload: reloadBalance } = useFetch<RetailerBalance>(`/retailers/${retailerId}/balance`)
  const { data: invoices } = useFetch<Paged<Invoice>>(`/invoices?retailerId=${retailerId}&pageSize=10`)
  const { data: payments, reload: reloadPayments } = useFetch<Paged<Payment>>(`/payments?retailerId=${retailerId}&pageSize=10`)

  function handlePaymentSaved() {
    reloadBalance()
    reloadPayments()
  }

  return (
    <section className="panel section">
      <h2>Account</h2>
      <p className="muted">Outstanding is open orders plus invoices, minus payments.</p>

      {balance && (
        <dl className="account-figures">
          <div>
            <dt>Outstanding</dt>
            <dd>{formatMoney(balance.outstanding)}</dd>
          </div>
          <div>
            <dt>Overdue</dt>
            <dd>{formatMoney(balance.overdue)}</dd>
          </div>
          <div>
            <dt>Available credit</dt>
            <dd>{formatMoney(balance.availableCredit)}</dd>
          </div>
          <div>
            <dt>Unbilled orders</dt>
            <dd>{formatMoney(balance.unbilledOrders)}</dd>
          </div>
        </dl>
      )}

      {canRecordPayment && <RecordPaymentForm retailerId={retailerId} onSaved={handlePaymentSaved} />}

      <h3>Latest invoices</h3>
      <table>
        <thead>
          <tr>
            <th>Invoice</th>
            <th>Issued</th>
            <th>Due</th>
            <th className="num">Amount</th>
          </tr>
        </thead>
        <tbody>
          {invoices?.items.map(i => (
            <tr key={i.id}>
              <td className="code">
                <Link to={`/orders/${i.orderId}`}>{i.invoiceNumber}</Link>
              </td>
              <td>{formatDate(i.issuedAtUtc)}</td>
              <td>{formatDate(i.dueAtUtc)}</td>
              <td className="num">{formatMoney(i.amount)}</td>
            </tr>
          ))}
          {invoices?.items.length === 0 && (
            <tr>
              <td colSpan={4} className="empty">
                No invoices yet. Dispatching an order creates one.
              </td>
            </tr>
          )}
        </tbody>
      </table>

      <h3>Latest payments</h3>
      <table>
        <thead>
          <tr>
            <th>Received</th>
            <th>Reference</th>
            <th className="num">Amount</th>
          </tr>
        </thead>
        <tbody>
          {payments?.items.map(p => (
            <tr key={p.id}>
              <td>{formatDay(p.receivedOn)}</td>
              <td>{p.reference ?? '—'}</td>
              <td className="num">{formatMoney(p.amount)}</td>
            </tr>
          ))}
          {payments?.items.length === 0 && (
            <tr>
              <td colSpan={3} className="empty">
                No payments yet.
              </td>
            </tr>
          )}
        </tbody>
      </table>
    </section>
  )
}
