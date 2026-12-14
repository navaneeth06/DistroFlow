import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import Pager from '../components/Pager'
import { formatMoney } from '../lib/money'
import type { OutstandingReportRow, Paged, SalesReport } from '../lib/types'
import { useFetch } from '../lib/useFetch'

const pageSize = 20

// yyyy-mm-dd in the user's own time zone, as a date input expects.
const toDateInput = (date: Date) => date.toLocaleDateString('en-CA')
const firstOfMonth = () => {
  const now = new Date()
  return toDateInput(new Date(now.getFullYear(), now.getMonth(), 1))
}

export default function ReportsPage() {
  return (
    <>
      <div className="page-header">
        <div>
          <h1>Reports</h1>
          <p className="subtitle">What retailers owe you and what you sold</p>
        </div>
      </div>
      <OutstandingReport />
      <SalesByProductReport />
    </>
  )
}

function OutstandingReport() {
  const [params, setParams] = useSearchParams()
  const page = Math.max(1, Number(params.get('page')) || 1)
  const { data, error } = useFetch<Paged<OutstandingReportRow>>(`/reports/outstanding?page=${page}&pageSize=${pageSize}`)

  return (
    <section className="section">
      <h2>Outstanding by retailer</h2>
      <p className="muted">Outstanding is open orders plus invoices, minus payments.</p>
      {error && <p className="error">{error}</p>}
      {data && (
        <div className="card">
          <table>
            <thead>
              <tr>
                <th>Code</th>
                <th>Retailer</th>
                <th className="num">Unbilled</th>
                <th className="num">Invoiced</th>
                <th className="num">Paid</th>
                <th className="num">Outstanding</th>
                <th className="num">Overdue</th>
                <th className="num">Credit limit</th>
                <th className="num">Available</th>
              </tr>
            </thead>
            <tbody>
              {data.items.map(r => (
                <tr key={r.retailerId}>
                  <td className="code">{r.code}</td>
                  <td>
                    <Link to={`/retailers/${r.retailerId}`}>{r.name}</Link>
                  </td>
                  <td className="num">{formatMoney(r.unbilledOrders)}</td>
                  <td className="num">{formatMoney(r.invoiced)}</td>
                  <td className="num">{formatMoney(r.paid)}</td>
                  <td className="num">{formatMoney(r.outstanding)}</td>
                  <td className={r.overdue > 0 ? 'num overdue' : 'num'}>{formatMoney(r.overdue)}</td>
                  <td className="num">{formatMoney(r.creditLimit)}</td>
                  <td className="num">{formatMoney(r.availableCredit)}</td>
                </tr>
              ))}
              {data.items.length === 0 && (
                <tr>
                  <td colSpan={9} className="empty">
                    No retailers yet.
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
    </section>
  )
}

function SalesByProductReport() {
  const [from, setFrom] = useState(firstOfMonth)
  const [to, setTo] = useState(() => toDateInput(new Date()))
  const { data, error } = useFetch<SalesReport>(from && to ? `/reports/sales?from=${from}&to=${to}` : null)

  const totalRevenue = data?.rows.reduce((sum, r) => sum + r.revenue, 0) ?? 0

  return (
    <section className="section">
      <h2>Sales by product</h2>
      <p className="muted">From invoices issued in this period, after scheme discounts.</p>
      <div className="form">
        <div className="row">
          <label>
            <span>From</span>
            <input type="date" value={from} max={to} onChange={e => setFrom(e.target.value)} />
          </label>
          <label>
            <span>To</span>
            <input type="date" value={to} min={from} onChange={e => setTo(e.target.value)} />
          </label>
        </div>
      </div>
      {error && <p className="error">{error}</p>}
      {data && (
        <div className="card">
          <table>
            <thead>
              <tr>
                <th>SKU</th>
                <th>Product</th>
                <th className="num">Qty</th>
                <th className="num">Free</th>
                <th className="num">Revenue</th>
              </tr>
            </thead>
            <tbody>
              {data.rows.map(r => (
                <tr key={r.productId}>
                  <td className="code">{r.sku}</td>
                  <td>{r.productName}</td>
                  <td className="num">{r.quantity}</td>
                  <td className="num">{r.freeQuantity}</td>
                  <td className="num">{formatMoney(r.revenue)}</td>
                </tr>
              ))}
              {data.rows.length === 0 && (
                <tr>
                  <td colSpan={5} className="empty">
                    No sales in this period.
                  </td>
                </tr>
              )}
            </tbody>
            {data.rows.length > 0 && (
              <tfoot>
                <tr>
                  <td colSpan={4}>Total</td>
                  <td className="num">{formatMoney(totalRevenue)}</td>
                </tr>
              </tfoot>
            )}
          </table>
        </div>
      )}
    </section>
  )
}
