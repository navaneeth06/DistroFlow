import { useState, type FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import { hasAnyRole, Roles } from '../auth/roles'
import Pager from '../components/Pager'
import { errorMessage, request } from '../lib/api'
import type { Paged, PriceList } from '../lib/types'
import { useFetch } from '../lib/useFetch'

const pageSize = 20

export default function PriceListsPage() {
  const { session } = useAuth()
  const isAdmin = hasAnyRole(session?.roles, Roles.Administrator)
  const [params, setParams] = useSearchParams()
  const page = Math.max(1, Number(params.get('page')) || 1)
  const { data, error, reload } = useFetch<Paged<PriceList>>(`/price-lists?page=${page}&pageSize=${pageSize}`)
  const [name, setName] = useState('')
  const [createError, setCreateError] = useState('')

  async function handleCreate(event: FormEvent) {
    event.preventDefault()
    setCreateError('')
    try {
      await request('/price-lists', { method: 'POST', body: { name } })
      setName('')
      reload()
    } catch (err) {
      setCreateError(errorMessage(err))
    }
  }

  return (
    <>
      <div className="page-header">
        <div>
          <h1>Price lists</h1>
          <p className="subtitle">Each retailer buys at the prices on their list.</p>
        </div>
        <span className="spacer" />
        {isAdmin && (
          <form className="inline-form" onSubmit={handleCreate}>
            <input placeholder="New price list name" value={name} onChange={e => setName(e.target.value)} required />
            <button type="submit">Add</button>
          </form>
        )}
      </div>
      {(error || createError) && <p className="error">{error || createError}</p>}
      {data && (
        <div className="card">
          <table>
            <thead>
              <tr>
                <th>Name</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {data.items.map(list => (
                <tr key={list.id}>
                  <td>
                    <Link to={`/price-lists/${list.id}`}>{list.name}</Link>
                  </td>
                  <td className="row-actions">
                    <Link className="btn-sm" to={`/price-lists/${list.id}`}>
                      {isAdmin ? 'Manage prices' : 'View prices'}
                    </Link>
                  </td>
                </tr>
              ))}
              {data.items.length === 0 && (
                <tr>
                  <td colSpan={2} className="empty">
                    No price lists yet.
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
