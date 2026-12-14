import { Link, useSearchParams } from 'react-router'
import Pager from '../components/Pager'
import { formatMoney } from '../lib/money'
import type { OutstandingReportRow, Paged } from '../lib/types'
import { useFetch } from '../lib/useFetch'

const pageSize = 20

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
