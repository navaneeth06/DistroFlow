import { useState, type KeyboardEvent } from 'react'
import type { Paged, Retailer } from '../lib/types'
import { useDebounced } from '../lib/useDebounced'
import { useFetch } from '../lib/useFetch'

type Props = {
  onSelect: (retailer: Retailer) => void
}

// Searches on the server, so it works the same with 10 retailers or 10,000.
export default function RetailerPicker({ onSelect }: Props) {
  const [text, setText] = useState('')
  const [open, setOpen] = useState(false)
  const [active, setActive] = useState(0)
  const search = useDebounced(text.trim())

  const { data } = useFetch<Paged<Retailer>>(
    open ? `/retailers?search=${encodeURIComponent(search)}&page=1&pageSize=8` : null,
  )
  const options = data?.items ?? []
  const activeIndex = Math.min(active, options.length - 1)

  function choose(retailer: Retailer) {
    onSelect(retailer)
    setText('')
    setOpen(false)
  }

  function handleKeyDown(event: KeyboardEvent<HTMLInputElement>) {
    if (event.key === 'ArrowDown') {
      event.preventDefault()
      setOpen(true)
      setActive(Math.min(activeIndex + 1, options.length - 1))
    } else if (event.key === 'ArrowUp') {
      event.preventDefault()
      setActive(Math.max(activeIndex - 1, 0))
    } else if (event.key === 'Enter' && open && options[activeIndex]) {
      event.preventDefault()
      choose(options[activeIndex])
    } else if (event.key === 'Escape') {
      setOpen(false)
    }
  }

  return (
    <div className="combobox">
      <input
        type="search"
        role="combobox"
        aria-label="Retailer"
        aria-autocomplete="list"
        aria-expanded={open}
        aria-controls="retailer-options"
        aria-activedescendant={open && options[activeIndex] ? `retailer-${options[activeIndex].id}` : undefined}
        placeholder="Search by name, code or phone"
        value={text}
        onChange={e => {
          setText(e.target.value)
          setOpen(true)
          setActive(0)
        }}
        onFocus={() => setOpen(true)}
        onBlur={() => setOpen(false)}
        onKeyDown={handleKeyDown}
      />
      {open && data && (
        <ul id="retailer-options" role="listbox" className="combobox-options">
          {options.map((r, i) => (
            <li
              key={r.id}
              id={`retailer-${r.id}`}
              role="option"
              aria-selected={i === activeIndex}
              // mousedown, not click: it runs before the input's blur closes the list.
              onMouseDown={e => {
                e.preventDefault()
                choose(r)
              }}
              onMouseEnter={() => setActive(i)}
            >
              <span className="code">{r.code}</span>
              <span className="combobox-name">{r.name}</span>
              <span className="muted">{r.phone}</span>
            </li>
          ))}
          {options.length === 0 && <li className="combobox-empty">No retailers match “{search}”.</li>}
        </ul>
      )}
    </div>
  )
}
