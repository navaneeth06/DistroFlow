import { useState } from 'react'
import { errorMessage, request } from '../lib/api'
import { formatDateTime } from '../lib/dates'
import { whatsAppUrl } from '../lib/share'
import type { Retailer } from '../lib/types'
import { useConfirm } from '../lib/useConfirm'

type OrderLink = { url: string; createdAtUtc: string }

export default function OrderLinkPanel({ retailer, onChanged }: { retailer: Retailer; onChanged: () => void }) {
  // Only the hash is stored on the server, so the link can be shown just this once.
  const [newLink, setNewLink] = useState<OrderLink | null>(null)
  const [copied, setCopied] = useState(false)
  const [error, setError] = useState('')
  const { confirm, dialog } = useConfirm()

  async function createLink() {
    if (retailer.hasOrderLink && !(await confirm('The current link will stop working. Create a new one?'))) return
    setError('')
    try {
      setNewLink(await request<OrderLink>(`/retailers/${retailer.id}/order-link`, { method: 'POST' }))
      setCopied(false)
      onChanged()
    } catch (err) {
      setError(errorMessage(err))
    }
  }

  async function revokeLink() {
    if (!(await confirm('Revoke the ordering link? The shop will no longer be able to order with it.'))) return
    setError('')
    try {
      await request(`/retailers/${retailer.id}/order-link`, { method: 'DELETE' })
      setNewLink(null)
      onChanged()
    } catch (err) {
      setError(errorMessage(err))
    }
  }

  async function copy(url: string) {
    await navigator.clipboard.writeText(url)
    setCopied(true)
  }

  return (
    <section className="panel section">
      {dialog}
      <div className="section-header">
        <div>
          <h2>Ordering link</h2>
          <p className="muted">
            {retailer.hasOrderLink && retailer.orderLinkCreatedAtUtc
              ? `Active since ${formatDateTime(retailer.orderLinkCreatedAtUtc)}. For security it can't be shown again, use Replace link to send a new one.`
              : 'No link yet. The shop orders through a private link, no login needed.'}
          </p>
        </div>
        <span className="spacer" />
        {retailer.hasOrderLink && (
          <button className="secondary" onClick={revokeLink}>
            Revoke
          </button>
        )}
        <button onClick={createLink}>{retailer.hasOrderLink ? 'Replace link' : 'Create link'}</button>
      </div>

      {newLink && (
        <div className="new-link">
          <p>Send this link to the shop now. For security it won't be shown again.</p>
          <div className="inline-form">
            <input readOnly value={newLink.url} onFocus={e => e.target.select()} />
            <button className="secondary" onClick={() => copy(newLink.url)}>
              {copied ? 'Copied' : 'Copy'}
            </button>
            <a
              className="button secondary"
              href={whatsAppUrl(retailer.phone, retailer.name, newLink.url)}
              target="_blank"
              rel="noreferrer"
            >
              Send on WhatsApp
            </a>
          </div>
        </div>
      )}
      {error && <p className="error">{error}</p>}
    </section>
  )
}
