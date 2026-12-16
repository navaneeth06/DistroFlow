import { useEffect, useRef, useState } from 'react'
import { useNavigate } from 'react-router'
import { errorMessage, request } from '../lib/api'
import { formatDateTime } from '../lib/dates'
import type { AppNotification, Paged } from '../lib/types'
import { useFetch } from '../lib/useFetch'

const RefreshEveryMs = 30_000

export default function NotificationBell() {
  const navigate = useNavigate()
  const [open, setOpen] = useState(false)
  const [error, setError] = useState('')
  const panelRef = useRef<HTMLDivElement>(null)

  const { data: unread, reload: reloadCount } = useFetch<{ count: number }>('/notifications/unread-count')
  const {
    data: list,
    error: listError,
    reload: reloadList,
  } = useFetch<Paged<AppNotification>>(open ? '/notifications?pageSize=10' : null)
  const count = unread?.count ?? 0

  useEffect(() => {
    const timer = setInterval(reloadCount, RefreshEveryMs)
    return () => clearInterval(timer)
  }, [reloadCount])

  // Close when the user clicks anywhere outside the panel.
  useEffect(() => {
    if (!open) return

    function closeOnOutsideClick(event: MouseEvent) {
      if (!panelRef.current?.contains(event.target as Node)) setOpen(false)
    }

    document.addEventListener('mousedown', closeOnOutsideClick)
    return () => document.removeEventListener('mousedown', closeOnOutsideClick)
  }, [open])

  function toggle() {
    setError('')
    setOpen(o => !o)
  }

  async function openNotification(notification: AppNotification) {
    if (!notification.isRead) {
      try {
        await request(`/notifications/${notification.id}/read`, { method: 'POST' })
      } catch (err) {
        setError(errorMessage(err))
        return
      }
      reloadCount()
    }

    setOpen(false)
    if (notification.link) navigate(notification.link)
  }

  async function markAllRead() {
    try {
      await request('/notifications/read-all', { method: 'POST' })
    } catch (err) {
      setError(errorMessage(err))
      return
    }
    reloadCount()
    reloadList()
  }

  return (
    <div className="notifications" ref={panelRef}>
      <button
        className="bell"
        aria-label={count > 0 ? `Notifications, ${count} unread` : 'Notifications'}
        aria-expanded={open}
        onClick={toggle}
      >
        <svg
          width="20"
          height="20"
          viewBox="0 0 24 24"
          fill="none"
          stroke="currentColor"
          strokeWidth="2"
          strokeLinecap="round"
          strokeLinejoin="round"
          aria-hidden="true"
        >
          <path d="M18 8a6 6 0 0 0-12 0c0 7-3 9-3 9h18s-3-2-3-9" />
          <path d="M13.73 21a2 2 0 0 1-3.46 0" />
        </svg>
        {count > 0 && <span className="bell-count">{count > 9 ? '9+' : count}</span>}
      </button>

      {open && (
        <div className="notification-panel">
          <div className="notification-head">
            <strong>Notifications</strong>
            {count > 0 && (
              <button className="btn-sm" onClick={markAllRead}>
                Mark all read
              </button>
            )}
          </div>

          {error && <p className="error">{error}</p>}
          {listError && <p className="muted notification-empty">Couldn't load notifications. Try again in a moment.</p>}
          {!listError && list?.items.length === 0 && <p className="muted notification-empty">No notifications yet.</p>}

          <ul>
            {list?.items.map(n => (
              <li key={n.id}>
                <button className={n.isRead ? 'notification' : 'notification unread'} onClick={() => openNotification(n)}>
                  <span>{n.message}</span>
                  <small>{formatDateTime(n.createdAtUtc)}</small>
                </button>
              </li>
            ))}
          </ul>
        </div>
      )}
    </div>
  )
}
