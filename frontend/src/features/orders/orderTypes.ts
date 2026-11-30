export type OrderStatus = 'Pending' | 'Confirmed' | 'Shipping' | 'Delivered' | 'Cancelled'

export interface OrderSummary {
  id: number
  orderCode: string
  status: OrderStatus
  finalTotal: number
  createdAt: string
  itemCount: number
  allowedActions: string[]
}

export interface OrderItem {
  id: number
  productId: number
  productName: string
  quantity: number
  unitPrice: number
  addonServicesSummary: string | null
  lineTotal: number
}

export interface OrderHistory {
  id: number
  oldStatus: OrderStatus | null
  newStatus: OrderStatus
  note: string | null
  changedAt: string
}

export interface OrderDetail extends Omit<OrderSummary, 'itemCount'> {
  subTotal: number
  discountAmount: number
  vatAmount: number
  shippingFee: number
  paymentMethod: string
  items: OrderItem[]
  histories: OrderHistory[]
}

export interface OrderNotification {
  id: number
  orderId: number
  orderCode: string
  status: OrderStatus
  changedAt: string
}

export const statusLabels: Record<OrderStatus, string> = {
  Pending: 'Chờ xác nhận', Confirmed: 'Đã xác nhận',
  Shipping: 'Đang giao', Delivered: 'Đã giao', Cancelled: 'Đã hủy',
}

export const statusStyles: Record<OrderStatus, string> = {
  Pending: 'bg-amber-50 text-amber-800',
  Confirmed: 'bg-blue-50 text-blue-800',
  Shipping: 'bg-indigo-50 text-indigo-800',
  Delivered: 'bg-emerald-50 text-emerald-800',
  Cancelled: 'bg-red-50 text-red-800',
}

export const money = (value: number) =>
  new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(value)

export const formatDate = (value: string) =>
  new Intl.DateTimeFormat('vi-VN', { dateStyle: 'short', timeStyle: 'short' })
    .format(new Date(/Z$|[+-]\d{2}:\d{2}$/.test(value) ? value : value + 'Z'))
