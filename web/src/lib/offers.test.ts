import { describe, expect, it } from 'vitest'
import { describeOffer, type Offer } from './offers'

const base: Offer = {
  name: 'Offer',
  type: '',
  buyQuantity: null,
  freeQuantity: null,
  minQuantity: null,
  discountPercent: null,
  validToUtc: '2027-03-31T00:00:00Z',
}

describe('describeOffer', () => {
  it('describes buy X get Y free', () => {
    expect(describeOffer({ ...base, type: 'BuyXGetYFree', buyQuantity: 10, freeQuantity: 1 })).toBe('Buy 10, get 1 free')
  })

  it('describes a volume discount', () => {
    expect(describeOffer({ ...base, type: 'VolumeDiscount', minQuantity: 20, discountPercent: 5 })).toBe('5% off on 20+')
  })
})
