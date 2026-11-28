import axios from 'axios'
import { apiClient } from '@/shared/apiClient'
import type { ApiResponse } from '@/shared/types'
import type { OrderDetail, OrderNotification, OrderSummary } from './orderTypes'

function unwrap<T>(response: ApiResponse<T>): T {
  if (!response.success || response.data === null) throw new Error(response.message ?? 'Không thể tải dữ liệu.')
  return response.data
}

export const ordersApi = {
  async list(signal?: AbortSignal) {
    const { data } = await apiClient.get<ApiResponse<OrderSummary[]>>('/orders/my', { signal })
    return unwrap(data)
  },
  async detail(id: number, signal?: AbortSignal) {
    const { data } = await apiClient.get<ApiResponse<OrderDetail>>('/orders/' + id, { signal })
    return unwrap(data)
  },
  async cancel(id: number) {
    const { data } = await apiClient.patch<ApiResponse<boolean>>('/orders/' + id + '/cancel')
    return unwrap(data)
  },
  async notifications(signal?: AbortSignal) {
    const { data } = await apiClient.get<ApiResponse<OrderNotification[]>>('/orders/notifications', { signal })
    return unwrap(data)
  },
}

export function orderError(error: unknown): string {
  if (axios.isAxiosError(error)) {
    if (error.response?.status === 401) return 'Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.'
    return error.response?.data?.title ?? 'Không thể kết nối hệ thống. Vui lòng thử lại.'
  }
  return error instanceof Error ? error.message : 'Đã xảy ra lỗi.'
}
