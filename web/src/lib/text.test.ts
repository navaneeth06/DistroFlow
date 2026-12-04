import { describe, expect, it } from 'vitest'
import { plural } from './text'

describe('plural', () => {
  it('uses the singular for one', () => {
    expect(plural(1, 'shop')).toBe('1 shop')
  })

  it('adds an s otherwise', () => {
    expect(plural(0, 'shop')).toBe('0 shops')
    expect(plural(3, 'product')).toBe('3 products')
  })
})
