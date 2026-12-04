import { useCallback, useEffect, useState } from 'react'
import { errorMessage, request } from './api'

// Pass null to skip loading, e.g. a form in "new" mode.
export function useFetch<T>(path: string | null, token?: string) {
  const [data, setData] = useState<T | null>(null)
  const [error, setError] = useState('')
  const [version, setVersion] = useState(0)

  useEffect(() => {
    if (path === null) return

    // Ignore a slow response that arrives after the user already moved on.
    let current = true

    request<T>(path, { token })
      .then(result => {
        if (!current) return
        setData(result)
        setError('')
      })
      .catch(err => {
        if (current) setError(errorMessage(err))
      })

    return () => {
      current = false
    }
  }, [path, token, version])

  const reload = useCallback(() => setVersion(v => v + 1), [])

  return { data, error, reload }
}
