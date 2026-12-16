import { NavLink, Outlet } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import { hasAnyRole, Roles } from '../auth/roles'
import type { Tenant } from '../lib/types'
import { useFetch } from '../lib/useFetch'
import type { TenantContext } from '../lib/useTenant'
import NotificationBell from './NotificationBell'

export default function Layout() {
  const { session, signOut } = useAuth()
  const isAdmin = hasAnyRole(session?.roles, Roles.Administrator)
  const canSeeReports = hasAnyRole(session?.roles, Roles.Administrator, Roles.AccountsStaff)
  const { data: tenant, reload: reloadTenant } = useFetch<Tenant>('/tenant')

  return (
    <>
      <header className="topbar">
        <img className="brand" src="/logo.png" alt="DistroFlow" />
        {tenant && (
          <span className="tenant">
            {tenant.logoUrl ? <img src={tenant.logoUrl} alt={tenant.name} /> : tenant.name}
          </span>
        )}
        <nav>
          <NavLink to="/dashboard">Dashboard</NavLink>
          <NavLink to="/products">Products</NavLink>
          <NavLink to="/price-lists">Price lists</NavLink>
          <NavLink to="/retailers">Retailers</NavLink>
          <NavLink to="/orders">Orders</NavLink>
          {canSeeReports && <NavLink to="/reports">Reports</NavLink>}
          {isAdmin && <NavLink to="/employees">Employees</NavLink>}
          {isAdmin && <NavLink to="/settings">Settings</NavLink>}
        </nav>
        <div className="right">
          <NotificationBell />
          {session?.roles.map(role => (
            <span key={role} className="badge">
              {role}
            </span>
          ))}
          <button className="secondary" onClick={signOut}>
            Sign out
          </button>
        </div>
      </header>
      <main className="page">
        <Outlet context={{ tenant, reloadTenant } satisfies TenantContext} />
      </main>
    </>
  )
}
