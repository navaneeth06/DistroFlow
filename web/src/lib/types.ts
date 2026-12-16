import type { Offer } from './offers'

export type Paged<T> = {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
}

// Not "Notification": that name is the browser's own notification API.
export type AppNotification = {
  id: string
  message: string
  link: string | null
  createdAtUtc: string
  isRead: boolean
}

export type Product = {
  id: string
  sku: string
  name: string
  description: string | null
  unit: string
  brand: string | null
  category: string | null
  imageUrl: string | null
  stockOnHand: number
  stockReserved: number
  stockAvailable: number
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

export type Retailer = {
  id: string
  code: string
  name: string
  phone: string
  email: string | null
  address: string | null
  priceListId: string
  creditLimit: number
  paymentTermsDays: number
  hasOrderLink: boolean
  orderLinkCreatedAtUtc: string | null
}

export type OrderStatus = 'Placed' | 'Approved' | 'Dispatched' | 'Delivered' | 'Cancelled'

export type Order = {
  id: string
  orderNumber: string
  retailerId: string
  status: OrderStatus
  subtotal: number
  discountTotal: number
  total: number
  placedAtUtc: string
}

export type OrderLine = {
  productId: string
  sku: string
  productName: string
  unit: string
  quantity: number
  freeQuantity: number
  unitPrice: number
  discountAmount: number
  lineTotal: number
}

export type OrderDetails = Order & {
  lines: OrderLine[]
}

export type Employee = {
  id: string
  fullName: string
  email: string | null
  phone: string | null
  employeeCode: string | null
  status: 'Active' | 'Deactivated' | 'Anonymised'
  roles: string[]
}

// A product as one retailer sees it: their price and the offers running now.
export type CatalogueProduct = {
  productId: string
  sku: string
  name: string
  description: string | null
  unit: string
  brand: string | null
  category: string | null
  imageUrl: string | null
  price: number
  offers: Offer[]
}

export type FacetCount = { value: string; count: number }

export type CatalogueFacets = { brands: FacetCount[]; categories: FacetCount[] }

export type Tenant = {
  id: string
  name: string
  email: string | null
  phone: string | null
  addressLine: string | null
  city: string | null
  state: string | null
  pinCode: string | null
  invoicePrefix: string
  timeZoneId: string
  logoUrl: string | null
}

export type RetailerBalance = {
  unbilledOrders: number
  invoiced: number
  paid: number
  outstanding: number
  overdue: number
  creditLimit: number
  availableCredit: number
}

export type OutstandingReportRow = RetailerBalance & {
  retailerId: string
  code: string
  name: string
}

export type WorkSummary = {
  awaitingApproval: number
  awaitingDispatch: number
  lowStock: number
  lowStockAt: number
  lowStockProducts: LowStockProduct[]
}

export type LowStockProduct = {
  productId: string
  sku: string
  name: string
  available: number
}

export type DailySales = {
  day: string
  amount: number
}

export type MoneySummary = {
  outstanding: number
  overdue: number
  salesThisMonth: number
}

export type SalesReportRow = {
  productId: string
  sku: string
  productName: string
  quantity: number
  freeQuantity: number
  revenue: number
}

export type SalesReport = {
  from: string
  to: string
  rows: SalesReportRow[]
}

export type Invoice = {
  id: string
  invoiceNumber: string
  orderId: string
  retailerId: string
  amount: number
  issuedAtUtc: string
  dueAtUtc: string
}

export type Payment = {
  id: string
  retailerId: string
  amount: number
  receivedOn: string
  reference: string | null
  recordedAtUtc: string
}
