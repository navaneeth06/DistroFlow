import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import { hasAnyRole, Roles } from '../auth/roles'
import Pager from '../components/Pager'
import ProductThumb from '../components/ProductThumb'
import SearchBox from '../components/SearchBox'
import { errorMessage, request } from '../lib/api'
import type { Paged, Product } from '../lib/types'
import { plural } from '../lib/text'
import { useFetch } from '../lib/useFetch'

const pageSize = 20

export default function ProductsPage() {
  const { session } = useAuth()
  const isAdmin = hasAnyRole(session?.roles, Roles.Administrator)
  const [params, setParams] = useSearchParams()
  const page = Math.max(1, Number(params.get('page')) || 1)
  const search = params.get('search') ?? ''
  const { data, error, reload } = useFetch<Paged<Product>>(`/products?page=${page}&pageSize=${pageSize}&search=${encodeURIComponent(search)}`)
  const [actionError, setActionError] = useState('')

  async function toggleActive(product: Product) {
    setActionError('')
    try {
      await request(`/products/${product.id}/${product.isActive ? 'deactivate' : 'activate'}`, { method: 'POST' })
      reload()
    } catch (err) {
      setActionError(errorMessage(err))
    }
  }

  return (
    <>
      <div className="page-header">
        <div>
          <h1>Products</h1>
          <p className="subtitle">{!data ? 'Your catalogue' : search ? plural(data.totalCount, 'match', 'matches') : `${plural(data.totalCount, 'product')} in your catalogue`}</p>
        </div>
        <span className="spacer" />
        {isAdmin && (
          <Link className="button" to="/products/new">
            New product
          </Link>
        )}
      </div>
      {(error || actionError) && <p className="error">{error || actionError}</p>}
      <div className="toolbar">
        <SearchBox
          value={search}
          onChange={text => setParams(text ? { search: text } : {})}
          placeholder="Search by name or SKU"
        />
      </div>
      {data && (
        <div className="card">
          <table>
            <thead>
              <tr>
                <th>SKU</th>
                <th>Name</th>
                <th>Brand</th>
                <th>Category</th>
                <th>Unit</th>
                <th className="num">Available</th>
                <th>Status</th>
                {isAdmin && <th />}
              </tr>
            </thead>
            <tbody>
              {data.items.map(p => (
                <tr key={p.id}>
                  <td className="code">{p.sku}</td>
                  <td>
                    <div className="product-cell">
                      <ProductThumb name={p.name} imageUrl={p.imageUrl} />
                      {isAdmin ? <Link to={`/products/${p.id}/edit`}>{p.name}</Link> : p.name}
                    </div>
                  </td>
                  <td>{p.brand ?? '—'}</td>
                  <td>{p.category ?? '—'}</td>
                  <td>{p.unit}</td>
                  <td className="num">{p.stockAvailable}</td>
                  <td>
                    <span className={p.isActive ? 'badge ok' : 'badge'}>{p.isActive ? 'Active' : 'Inactive'}</span>
                  </td>
                  {isAdmin && (
                    <td className="row-actions">
                      <Link className="btn-sm" to={`/products/${p.id}/edit`}>
                        Edit
                      </Link>
                      <button className="btn-sm" onClick={() => toggleActive(p)}>
                        {p.isActive ? 'Deactivate' : 'Activate'}
                      </button>
                    </td>
                  )}
                </tr>
              ))}
              {data.items.length === 0 && (
                <tr>
                  <td colSpan={isAdmin ? 8 : 7} className="empty">
                    {search ? `No products match “${search}”.` : 'No products yet.'}
                  </td>
                </tr>
              )}
            </tbody>
          </table>
          <Pager
            page={data.page}
            pageSize={data.pageSize}
            totalCount={data.totalCount}
            onChange={next => setParams(search ? { search, page: String(next) } : { page: String(next) })}
          />
        </div>
      )}
    </>
  )
}
