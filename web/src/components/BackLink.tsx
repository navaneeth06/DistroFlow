import { Link } from 'react-router'

// Always goes to the parent page, so it works the same when a page is opened from a shared URL.
export default function BackLink({ to, children }: { to: string; children: string }) {
  return (
    <Link className="back-link" to={to}>
      ← {children}
    </Link>
  )
}
