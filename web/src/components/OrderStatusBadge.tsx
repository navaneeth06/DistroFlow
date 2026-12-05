import type { OrderStatus } from '../lib/types'

export default function OrderStatusBadge({ status }: { status: OrderStatus }) {
  return <span className={`badge status-${status.toLowerCase()}`}>{status}</span>
}
