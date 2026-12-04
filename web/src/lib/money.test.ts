import { describe, expect, it } from 'vitest'
import { formatMoney } from './money'

describe('formatMoney', () => {
  it('uses Indian digit grouping and two decimals', () => {
    expect(formatMoney(1234567.5)).toBe('₹12,34,567.50')
  })

  it('formats zero', () => {
    expect(formatMoney(0)).toBe('₹0.00')
  })
})
