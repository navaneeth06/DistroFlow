import type { FacetCount } from '../../lib/types'

type Props = {
  label: string
  options: FacetCount[]
  value: string
  onChange: (value: string) => void
}

export default function FacetFilter({ label, options, value, onChange }: Props) {
  // Keep the picked option visible even when a new search leaves it with no products.
  const shown = value && !options.some(o => o.value === value) ? [...options, { value, count: 0 }] : options
  if (shown.length === 0) return null

  return (
    <div className="facet" role="group" aria-label={label}>
      <span className="facet-label">{label}</span>
      <div className="facet-chips">
        <button type="button" className="chip" aria-pressed={value === ''} onClick={() => onChange('')}>
          All
        </button>
        {shown.map(option => (
          <button
            key={option.value}
            type="button"
            className="chip"
            aria-pressed={value === option.value}
            onClick={() => onChange(option.value)}
          >
            {option.value} <span className="chip-count">{option.count}</span>
          </button>
        ))}
      </div>
    </div>
  )
}
