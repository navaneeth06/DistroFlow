export type Offer = {
  name: string
  type: string
  buyQuantity: number | null
  freeQuantity: number | null
  minQuantity: number | null
  discountPercent: number | null
  validToUtc: string
}

export function describeOffer(offer: Offer): string {
  if (offer.type === 'BuyXGetYFree') return `Buy ${offer.buyQuantity}, get ${offer.freeQuantity} free`
  return `${offer.discountPercent}% off on ${offer.minQuantity}+`
}
