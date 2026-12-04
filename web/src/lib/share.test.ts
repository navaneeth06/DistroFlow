import { describe, expect, it } from 'vitest'
import { whatsAppUrl } from './share'

describe('whatsAppUrl', () => {
  it('uses digits only for the number and encodes the message', () => {
    const url = whatsAppUrl('+919876543210', 'Sri Lakshmi Stores', 'http://localhost:5173/order/abc')
    expect(url).toBe(
      'https://wa.me/919876543210?text=' +
        encodeURIComponent('Hi Sri Lakshmi Stores, you can place your orders here: http://localhost:5173/order/abc'),
    )
  })
})
