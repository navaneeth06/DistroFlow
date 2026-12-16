import { describe, expect, it } from 'vitest'
import { isSameLocalDay, timeAgo } from './dates'

const now = new Date('2026-12-16T10:00:00Z')
const ago = (ms: number) => new Date(now.getTime() - ms).toISOString()
const minute = 60_000

describe('timeAgo', () => {
  it('says just now for under a minute', () => {
    expect(timeAgo(ago(30_000), now)).toBe('Just now')
  })

  it('counts minutes, hours and days', () => {
    expect(timeAgo(ago(5 * minute), now)).toBe('5 min ago')
    expect(timeAgo(ago(3 * 60 * minute), now)).toBe('3 h ago')
    expect(timeAgo(ago(2 * 24 * 60 * minute), now)).toBe('2 d ago')
  })

  it('shows the date after a week', () => {
    expect(timeAgo('2026-12-01T10:00:00Z', now)).toBe('1 Dec 2026')
  })
})

describe('isSameLocalDay', () => {
  it('matches the same day only', () => {
    expect(isSameLocalDay(now.toISOString(), now)).toBe(true)
    expect(isSameLocalDay(ago(3 * 24 * 60 * minute), now)).toBe(false)
  })
})
