import { useState, type FormEvent } from 'react'
import { errorMessage, request } from '../lib/api'
import { formatMoney } from '../lib/money'
import type { Retailer } from '../lib/types'

export default function CreditLimitForm({ retailer, onSaved }: { retailer: Retailer; onSaved: () => void }) {
  const [amount, setAmount] = useState(String(retailer.creditLimit))
  const [error, setError] = useState('')
  const [saved, setSaved] = useState(false)

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError('')
    setSaved(false)
    try {
      await request(`/retailers/${retailer.id}/credit-limit`, { method: 'PUT', body: { creditLimit: Number(amount) } })
      setSaved(true)
      onSaved()
    } catch (err) {
      setError(errorMessage(err))
    }
  }

  return (
    <section className="panel section">
      <h2>Credit limit</h2>
      <p className="muted">
        Orders are refused when what the retailer owes plus the new order would go over this amount. Currently{' '}
        {formatMoney(retailer.creditLimit)}.
      </p>
      <form className="inline-form" onSubmit={handleSubmit}>
        <input
          type="number"
          min="0"
          step="0.01"
          value={amount}
          onChange={e => setAmount(e.target.value)}
          required
        />
        <button type="submit">Save limit</button>
        {saved && <span className="success">Saved</span>}
      </form>
      {error && <p className="error">{error}</p>}
    </section>
  )
}
