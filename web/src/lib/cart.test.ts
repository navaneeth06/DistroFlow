import { describe, expect, it } from 'vitest'
import { estimateSubtotal, orderLines } from './cart'
import type { PriceListItem } from './types'

const item = (productId: string, price: number): PriceListItem => ({
  productId,
  sku: productId,
  productName: productId,
  unit: 'PCS',
  price,
})

describe('orderLines', () => {
  it('keeps only whole positive quantities', () => {
    expect(orderLines({ a: '2', b: '0', c: '', d: '1.5', e: '-1' })).toEqual([{ productId: 'a', quantity: 2 }])
  })
})

describe('estimateSubtotal', () => {
  it('adds price times quantity without floating point drift', () => {
    // 0.1 * 3 is 0.30000000000000004 in plain JS numbers.
    expect(estimateSubtotal([item('a', 0.1)], { a: '3' })).toBe(0.3)
  })

  it('sums several lines and ignores unknown products', () => {
    expect(estimateSubtotal([item('a', 145.5), item('b', 32)], { a: '2', b: '10', x: '5' })).toBe(611)
  })
})
