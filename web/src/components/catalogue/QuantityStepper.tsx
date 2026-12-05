import { maxQuantity } from '../../lib/cart'

type Props = {
  label: string
  value: number
  onChange: (quantity: number) => void
}

export default function QuantityStepper({ label, value, onChange }: Props) {
  return (
    <div className="stepper">
      <button type="button" className="secondary" onClick={() => onChange(value - 1)} aria-label={`One less ${label}`}>
        −
      </button>
      <input
        type="number"
        min="0"
        max={maxQuantity}
        inputMode="numeric"
        aria-label={`Quantity of ${label}`}
        value={value || ''}
        onChange={e => onChange(Number(e.target.value) || 0)}
      />
      <button type="button" className="secondary" onClick={() => onChange(value + 1)} aria-label={`One more ${label}`}>
        +
      </button>
    </div>
  )
}
