export interface Order {
  id: number; orderCode: string; customerName: string; email: string; status: string;
  finalTotal: number; paymentMethod: string; createdAt: string; allowedActions: string[];
  items: { productId: number; productName: string; quantity: number; unitPrice: number }[];
  history: { status: string; note: string | null; changedAt: string }[];
}
export interface Dashboard {
  isDemo: boolean; revenue: number; orderCount: number; pendingOrders: number;
  productCount: number; lowStockProducts: number; recentOrders: Order[];
  dailyRevenue: { date: string; revenue: number }[];
  dailyActivity: { date: string; revenue: number; orders: number; pending: number }[];
  productCategories: { name: string; count: number }[];
  statusCounts: { status: string; count: number }[];
}
export interface OrderPage { isDemo: boolean; items: Order[]; total: number; page: number; pageSize: number }
export const money = (value: number) => new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(value)
export const dateTime = (value: string) => new Date(value.endsWith('Z') ? value : value + 'Z').toLocaleString('vi-VN')
export const statuses: Record<string, string> = {
  Pending: 'Chờ duyệt', Confirmed: 'Đã xác nhận', Shipping: 'Đang giao', Delivered: 'Đã giao', Cancelled: 'Đã hủy',
}
