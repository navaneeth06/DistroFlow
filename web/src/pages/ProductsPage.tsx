import { useSearchParams } from 'react-router'
import Pager from '../components/Pager'
import type { Paged, Product } from '../lib/types'
import { useFetch } from '../lib/useFetch'

const pageSize = 20

export default function ProductsPage() {
  const [params, setParams] = useSearchParams()
  const page = Math.max(1, Number(params.get('page')) || 1)
  const { data, error } = useFetch<Paged<Product>>(`/products?page=${page}&pageSize=${pageSize}`)

  return (
    <>
      <h1>Products</h1>
      {error && <p className="error">{error}</p>}
      {data && (
        <>
          <table>
            <thead>
              <tr>
                <th>SKU</th>
                <th>Name</th>
                <th>Unit</th>
                <th>Status</th>
              </tr>
            </thead>
            <tbody>
              {data.items.map(p => (
                <tr key={p.id}>
                  <td>{p.sku}</td>
                  <td>{p.name}</td>
                  <td>{p.unit}</td>
                  <td className={p.isActive ? '' : 'muted'}>{p.isActive ? 'Active' : 'Inactive'}</td>
                </tr>
              ))}
              {data.items.length === 0 && (
                <tr>
                  <td colSpan={4} className="muted">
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
        </>
      )}
    </>
  )
}
