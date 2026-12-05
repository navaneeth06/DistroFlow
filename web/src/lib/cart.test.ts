import { describe, expect, it } from 'vitest'
import { cartLines, cartSubtotal, maxQuantity, withQuantity, type Cart } from './cart'

const soap = { productId: 's', name: 'Soap', sku: 'SOAP', unit: 'PCS', price: 32.5, imageUrl: null }

describe('withQuantity', () => {
  it('adds, updates and removes an item without changing the old cart', () => {
    const empty: Cart = {}
    const added = withQuantity(empty, soap, 2)
    const updated = withQuantity(added, soap, 5)
    const removed = withQuantity(updated, soap, 0)

    expect(empty).toEqual({})
    expect(added.s.quantity).toBe(2)
    expect(updated.s.quantity).toBe(5)
    expect(removed).toEqual({})
  })

  it('keeps whole quantities within the limit', () => {
    expect(withQuantity({}, soap, 2.7).s.quantity).toBe(2)
    expect(withQuantity({}, soap, 10_000_000).s.quantity).toBe(maxQuantity)
  })

  it('stores only the fields the cart needs', () => {
    const fromShop = { ...soap, offers: [], description: 'long text' }
    expect(Object.keys(withQuantity({}, fromShop, 1).s).sort()).toEqual(
      ['imageUrl', 'name', 'price', 'productId', 'quantity', 'sku', 'unit'],
    )
  })
})

describe('cartSubtotal and cartLines', () => {
  it('totals in paise and sends only id and quantity', () => {
    const cart = withQuantity(withQuantity({}, soap, 3), { ...soap, productId: 'o', price: 0.1 }, 3)
    expect(cartSubtotal(cart)).toBe(97.8)
    expect(cartLines(cart)).toEqual([
      { productId: 's', quantity: 3 },
      { productId: 'o', quantity: 3 },
    ])
  })
})
