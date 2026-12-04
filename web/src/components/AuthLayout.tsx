import type { ReactNode } from 'react'

// Shared by the sign-in and set-password pages.
export default function AuthLayout({ children }: { children: ReactNode }) {
  return (
    <main className="login">
      <section className="login-form">
        <img className="logo" src="/logo.png" alt="DistroFlow" />
        {children}
      </section>

      <aside className="login-side">
        <p className="headline">Take orders from every retailer, without the phone calls.</p>
        <ul>
          <li>Prices and schemes set per retailer</li>
          <li>Credit limit checked on every order</li>
          <li>A private ordering link for each shop</li>
        </ul>
      </aside>
    </main>
  )
}
