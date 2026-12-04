import { Link, useSearchParams } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import { hasAnyRole, Roles } from '../auth/roles'
import Pager from '../components/Pager'
import { formatMoney } from '../lib/money'
import type { Paged, PriceList, Retailer } from '../lib/types'
import { plural } from '../lib/text'
import { useFetch } from '../lib/useFetch'

const pageSize = 20

export default function RetailersPage() {
  const { session } = useAuth()
  const canManage = hasAnyRole(session?.roles, Roles.Administrator, Roles.SalesStaff)
  const [params, setParams] = useSearchParams()
  const page = Math.max(1, Number(params.get('page')) || 1)
  const { data, error } = useFetch<Paged<Retailer>>(`/retailers?page=${page}&pageSize=${pageSize}`)
  const { data: priceLists } = useFetch<Paged<PriceList>>('/price-lists?page=1&pageSize=100')

  const priceListName = (id: string) => priceLists?.items.find(p => p.id === id)?.name ?? '—'

  return (
    <>
      <div className="page-header">
        <div>
          <h1>Retailers</h1>
          <p className="subtitle">{data ? `${plural(data.totalCount, 'shop')} buying from you` : 'Shops buying from you'}</p>
        </div>
        <span className="spacer" />
        {canManage && (
          <Link className="button" to="/retailers/new">
            New retailer
          </Link>
        )}
      </div>
      {error && <p className="error">{error}</p>}
      {data && (
        <div className="card">
          <table>
            <thead>
              <tr>
                <th>Code</th>
                <th>Name</th>
                <th>Phone</th>
                <th>Price list</th>
                <th className="num">Credit limit</th>
                <th>Ordering link</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {data.items.map(r => (
                <tr key={r.id}>
                  <td className="code">{r.code}</td>
                  <td>
                    <Link to={`/retailers/${r.id}`}>{r.name}</Link>
                  </td>
                  <td>{r.phone}</td>
                  <td>{priceListName(r.priceListId)}</td>
                  <td className="num">{formatMoney(r.creditLimit)}</td>
                  <td>
                    <span className={r.hasOrderLink ? 'badge ok' : 'badge'}>{r.hasOrderLink ? 'Active' : 'None'}</span>
                  </td>
                  <td className="row-actions">
                    <Link className="btn-sm" to={`/retailers/${r.id}`}>
                      View
                    </Link>
                    {canManage && (
                      <Link className="btn-sm" to={`/retailers/${r.id}/edit`}>
                        Edit
                      </Link>
                    )}
                  </td>
                </tr>
              ))}
              {data.items.length === 0 && (
                <tr>
                  <td colSpan={7} className="empty">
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
    </>
  )
}
