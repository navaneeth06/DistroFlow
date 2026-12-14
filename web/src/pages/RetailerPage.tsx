import { Link, useParams } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import { hasAnyRole, Roles } from '../auth/roles'
import AccountPanel from '../components/AccountPanel'
import BackLink from '../components/BackLink'
import CreditLimitForm from '../components/CreditLimitForm'
import OrderLinkPanel from '../components/OrderLinkPanel'
import { formatMoney } from '../lib/money'
import type { PriceList, Retailer } from '../lib/types'
import { useFetch } from '../lib/useFetch'

export default function RetailerPage() {
  const { id } = useParams()
  const { session } = useAuth()
  const canManage = hasAnyRole(session?.roles, Roles.Administrator, Roles.SalesStaff)
  const canSetCredit = hasAnyRole(session?.roles, Roles.Administrator, Roles.Approver)
  const { data: retailer, error, reload } = useFetch<Retailer>(`/retailers/${id}`)
  const { data: priceList } = useFetch<PriceList>(retailer ? `/price-lists/${retailer.priceListId}` : null)

  if (error) return <p className="error">{error}</p>
  if (!retailer) return <p className="muted">Loading…</p>

  return (
    <>
      <div className="page-header">
        <div>
          <BackLink to="/retailers">Back to retailers</BackLink>
          <h1>{retailer.name}</h1>
          <p className="subtitle">{retailer.code}</p>
        </div>
        <span className="spacer" />
        {canManage && (
          <>
            <Link className="button secondary" to={`/retailers/${retailer.id}/edit`}>
              Edit
            </Link>
            <Link className="button" to={`/orders/new?retailerId=${retailer.id}`}>
              Place order
            </Link>
          </>
        )}
      </div>

      <div className="panel">
        <dl className="details">
          <dt>Phone</dt>
          <dd>{retailer.phone}</dd>
          <dt>Email</dt>
          <dd>{retailer.email ?? '—'}</dd>
          <dt>Address</dt>
          <dd>{retailer.address ?? '—'}</dd>
          <dt>Price list</dt>
          <dd>{priceList ? <Link to={`/price-lists/${priceList.id}`}>{priceList.name}</Link> : '—'}</dd>
          <dt>Credit limit</dt>
          <dd>{formatMoney(retailer.creditLimit)}</dd>
          <dt>Payment terms</dt>
          <dd>{retailer.paymentTermsDays === 0 ? 'Cash on delivery' : `${retailer.paymentTermsDays} days`}</dd>
        </dl>
      </div>

      <AccountPanel retailerId={retailer.id} />
      {canManage && <OrderLinkPanel retailer={retailer} onChanged={reload} />}
      {canSetCredit && <CreditLimitForm retailer={retailer} onSaved={reload} />}
    </>
  )
}
