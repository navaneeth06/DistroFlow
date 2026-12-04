import { useEffect, useState } from 'react'

type Props = {
  value: string
  onChange: (value: string) => void
  placeholder: string
}

// Waits until typing pauses, so the API gets one request instead of one per key.
export default function SearchBox({ value, onChange, placeholder }: Props) {
  const [text, setText] = useState(value)

  useEffect(() => {
    if (text.trim() === value) return
    const timer = setTimeout(() => onChange(text.trim()), 300)
    return () => clearTimeout(timer)
  }, [text, value, onChange])

  return (
    <input
      type="search"
      className="search"
      placeholder={placeholder}
      value={text}
      onChange={e => setText(e.target.value)}
      aria-label={placeholder}
    />
  )
}
