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
