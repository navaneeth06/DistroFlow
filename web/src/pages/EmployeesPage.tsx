import { Link, useSearchParams } from 'react-router'
import Pager from '../components/Pager'
import { plural } from '../lib/text'
import type { Employee, Paged } from '../lib/types'
import { useFetch } from '../lib/useFetch'

const pageSize = 20

export default function EmployeesPage() {
  const [params, setParams] = useSearchParams()
  const page = Math.max(1, Number(params.get('page')) || 1)
  const { data, error } = useFetch<Paged<Employee>>(`/employees?page=${page}&pageSize=${pageSize}`)

  return (
    <>
      <div className="page-header">
        <div>
          <h1>Employees</h1>
          <p className="subtitle">{data ? `${plural(data.totalCount, 'person', 'people')} on your team` : 'Your team'}</p>
        </div>
        <span className="spacer" />
        <Link className="button" to="/employees/new">
          Invite employee
        </Link>
      </div>
      {error && <p className="error">{error}</p>}
      {data && (
        <div className="card">
          <table>
            <thead>
              <tr>
                <th>Name</th>
                <th>Email</th>
                <th>Roles</th>
                <th>Status</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {data.items.map(e => (
                <tr key={e.id}>
                  <td>
                    <Link to={`/employees/${e.id}`}>{e.fullName}</Link>
                  </td>
                  <td className="muted">{e.email ?? '—'}</td>
                  <td>
                    {e.roles.map(role => (
                      <span key={role} className="badge role-badge">
                        {role}
                      </span>
                    ))}
                  </td>
                  <td>
                    <span className={e.status === 'Active' ? 'badge ok' : 'badge'}>{e.status}</span>
                  </td>
                  <td className="row-actions">
                    <Link className="btn-sm" to={`/employees/${e.id}`}>
                      Manage
                    </Link>
                  </td>
                </tr>
              ))}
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
