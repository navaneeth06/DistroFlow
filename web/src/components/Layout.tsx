import { NavLink, Outlet } from 'react-router'
import { useAuth } from '../auth/AuthContext'

export default function Layout() {
  const { session, signOut } = useAuth()

  return (
    <>
      <header className="topbar">
        <img className="brand" src="/logo.png" alt="DistroFlow" />
        <nav>
          <NavLink to="/products">Products</NavLink>
          <NavLink to="/price-lists">Price lists</NavLink>
          <NavLink to="/retailers">Retailers</NavLink>
          <NavLink to="/orders">Orders</NavLink>
        </nav>
        <div className="right">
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
        <Outlet />
      </main>
    </>
  )
}
