import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import { hasAnyRole, Roles } from '../auth/roles'
import Pager from '../components/Pager'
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
  const { data, error, reload } = useFetch<Paged<Product>>(`/products?page=${page}&pageSize=${pageSize}`)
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
          <p className="subtitle">{data ? `${plural(data.totalCount, 'product')} in your catalogue` : 'Your catalogue'}</p>
        </div>
        <span className="spacer" />
        {isAdmin && (
          <Link className="button" to="/products/new">
            New product
          </Link>
        )}
      </div>
      {(error || actionError) && <p className="error">{error || actionError}</p>}
      {data && (
        <div className="card">
          <table>
            <thead>
              <tr>
                <th>SKU</th>
                <th>Name</th>
                <th>Unit</th>
                <th>Status</th>
                {isAdmin && <th />}
              </tr>
            </thead>
            <tbody>
              {data.items.map(p => (
                <tr key={p.id}>
                  <td className="code">{p.sku}</td>
                  <td>{isAdmin ? <Link to={`/products/${p.id}/edit`}>{p.name}</Link> : p.name}</td>
                  <td>{p.unit}</td>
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
                  <td colSpan={isAdmin ? 5 : 4} className="empty">
                    No products yet.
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
