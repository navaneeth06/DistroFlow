import { useState, type FormEvent } from 'react'
import { errorMessage, request } from '../lib/api'
import { formatDay } from '../lib/dates'
import { formatMoney } from '../lib/money'
import { useConfirm } from '../lib/useConfirm'

// Today in the user's own time zone, as the yyyy-mm-dd a date input expects.
const today = () => new Date().toLocaleDateString('en-CA')

export default function RecordPaymentForm({ retailerId, onSaved }: { retailerId: string; onSaved: () => void }) {
  const [amount, setAmount] = useState('')
  const [receivedOn, setReceivedOn] = useState(today)
  const [reference, setReference] = useState('')
  const [error, setError] = useState('')
  const [saved, setSaved] = useState(false)
  const [saving, setSaving] = useState(false)
  const { confirm, dialog } = useConfirm()

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    // Payments can't be edited or deleted, so the amount and date are checked once more.
    const message = `Record ${formatMoney(Number(amount))} received on ${formatDay(receivedOn)}? A payment can't be edited or deleted afterwards.`
    if (!(await confirm(message))) return
    setError('')
    setSaved(false)
    setSaving(true)
    try {
      await request('/payments', {
        method: 'POST',
        body: { retailerId, amount: Number(amount), receivedOn, reference: reference.trim() || null },
      })
      setAmount('')
      setReference('')
      setSaved(true)
      onSaved()
    } catch (err) {
      setError(errorMessage(err))
    } finally {
      setSaving(false)
    }
  }

  return (
    <form className="form" onSubmit={handleSubmit}>
      {dialog}
      <h3>Record payment</h3>
      <div className="row">
        <label>
          <span>Amount</span>
          <input type="number" min="0.01" step="0.01" value={amount} onChange={e => setAmount(e.target.value)} required />
        </label>
        <label>
          <span>Received on</span>
          <input type="date" value={receivedOn} onChange={e => setReceivedOn(e.target.value)} required />
        </label>
        <label className="grow">
          <span>Reference (optional)</span>
          <input
            value={reference}
            onChange={e => setReference(e.target.value)}
            maxLength={100}
            placeholder="UPI ref or cheque number"
          />
        </label>
      </div>
      {error && <p className="error">{error}</p>}
      <div className="actions">
        <button type="submit" disabled={saving}>
          {saving ? 'Saving…' : 'Record payment'}
        </button>
        {saved && <span className="success">Payment recorded</span>}
      </div>
    </form>
  )
}
