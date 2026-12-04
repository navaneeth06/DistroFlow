import { NavLink, Outlet } from 'react-router'
import { useAuth } from '../auth/AuthContext'

export default function Layout() {
  const { session, signOut } = useAuth()

  return (
    <>
      <header className="topbar">
        <span className="brand">DistroFlow</span>
        <nav>
          <NavLink to="/products">Products</NavLink>
        </nav>
        <div className="right">
          <span>{session?.roles.join(', ')}</span>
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
