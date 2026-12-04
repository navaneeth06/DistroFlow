import type { PriceListItem } from './types'

export type Quantities = Record<string, string>

export function orderLines(quantities: Quantities) {
  return Object.entries(quantities)
    .map(([productId, quantity]) => ({ productId, quantity: Number(quantity) }))
    .filter(line => Number.isInteger(line.quantity) && line.quantity > 0)
}

// Only a preview: offers and the real total are worked out by the server.
export function estimateSubtotal(items: Pick<PriceListItem, 'productId' | 'price'>[], quantities: Quantities): number {
  const paise = orderLines(quantities).reduce((sum, line) => {
    const item = items.find(i => i.productId === line.productId)
    return item ? sum + Math.round(item.price * 100) * line.quantity : sum
  }, 0)
  return paise / 100
}
