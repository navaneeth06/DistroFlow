import { useCallback, useEffect, useState } from 'react'
import { ApiError, request } from './api'

export function useFetch<T>(path: string) {
  const [data, setData] = useState<T | null>(null)
  const [error, setError] = useState('')
  const [version, setVersion] = useState(0)

  useEffect(() => {
    // Ignore a slow response that arrives after the user already moved on.
    let current = true

    request<T>(path)
      .then(result => {
        if (!current) return
        setData(result)
        setError('')
      })
      .catch(err => {
        if (current) setError(err instanceof ApiError ? err.message : 'Could not reach the server.')
      })

    return () => {
      current = false
    }
  }, [path, version])

  const reload = useCallback(() => setVersion(v => v + 1), [])

  return { data, error, reload }
}
