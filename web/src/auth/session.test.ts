import { describe, expect, it } from 'vitest'
import { isExpired } from './session'

describe('isExpired', () => {
  const now = new Date('2026-12-04T10:00:00Z')

  it('is false before the expiry time', () => {
    expect(isExpired('2026-12-04T10:30:00Z', now)).toBe(false)
  })

  it('is true at or after the expiry time', () => {
    expect(isExpired('2026-12-04T10:00:00Z', now)).toBe(true)
    expect(isExpired('2026-12-04T09:00:00Z', now)).toBe(true)
  })
})
