export type Paged<T> = {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
}

export type Product = {
  id: string
  sku: string
  name: string
  description: string | null
  unit: string
  isActive: boolean
}

export type PriceList = {
  id: string
  name: string
  createdAtUtc: string
}

export type PriceListItem = {
  productId: string
  sku: string
  productName: string
  unit: string
  price: number
}

export type PriceListDetails = PriceList & {
  items: PriceListItem[]
}
