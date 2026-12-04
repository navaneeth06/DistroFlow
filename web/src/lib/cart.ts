import type { PriceListItem } from './types'

export const maxQuantity = 100000

// What the cart keeps about a product, so it can show and total items from any page of results.
export type CartItem = {
  productId: string
  name: string
  sku: string
  unit: string
  price: number
  imageUrl: string | null
  quantity: number
}

export type Cart = Record<string, CartItem>

export function withQuantity(cart: Cart, product: Omit<CartItem, 'quantity'>, quantity: number): Cart {
  const next = { ...cart }
  const whole = Math.min(Math.floor(quantity), maxQuantity)
  if (whole > 0) {
    const { productId, name, sku, unit, price, imageUrl } = product
    next[productId] = { productId, name, sku, unit, price, imageUrl, quantity: whole }
  } else {
    delete next[product.productId]
  }
  return next
}

export function cartLines(cart: Cart) {
  return Object.values(cart).map(item => ({ productId: item.productId, quantity: item.quantity }))
}

// Only a preview: offers and the real total are worked out by the server.
export function cartSubtotal(cart: Cart): number {
  const paise = Object.values(cart).reduce((sum, item) => sum + Math.round(item.price * 100) * item.quantity, 0)
  return paise / 100
}

export type Quantities = Record<string, string>

export function orderLines(quantities: Quantities) {
  return Object.entries(quantities)
    .map(([productId, quantity]) => ({ productId, quantity: Number(quantity) }))
    .filter(line => Number.isInteger(line.quantity) && line.quantity > 0)
}

export function estimateSubtotal(items: Pick<PriceListItem, 'productId' | 'price'>[], quantities: Quantities): number {
  const paise = orderLines(quantities).reduce((sum, line) => {
    const item = items.find(i => i.productId === line.productId)
    return item ? sum + Math.round(item.price * 100) * line.quantity : sum
  }, 0)
  return paise / 100
}
