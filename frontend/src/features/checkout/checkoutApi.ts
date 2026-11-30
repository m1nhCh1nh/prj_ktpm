import axios from 'axios'
import { apiClient } from '@/shared/apiClient'
import type { ApiResponse } from '@/shared/types'
import type { CartItem, CheckoutOptions, CheckoutQuote, PlaceOrderResult, QuoteLine, Recipient } from './types'

const toRequestItems = (items: CartItem[]) => items.map(item => ({
  productId: item.productId,
  quantity: item.quantity,
  addonSurcharge: item.addonSurcharge,
  addonServicesSummary: item.addonServicesSummary,
}))

export interface CheckoutSelection {
  items: CartItem[]
  voucherCode: string
  shippingMethod: string
  paymentMethod?: string
}

function unwrap<T>(response: { data: ApiResponse<T> }): T {
  if (response.data.data === null) throw new Error('Máy chủ không trả về dữ liệu.')
  return response.data.data
}

export async function fetchCheckoutOptions(signal?: AbortSignal) {
  return unwrap(await apiClient.get<ApiResponse<CheckoutOptions>>('/checkout/options', { signal }))
}

/** Đồng bộ giá + tồn kho của giỏ (không cần đăng nhập). Kết quả cùng thứ tự với `items`. */
export async function syncCartLines(items: CartItem[], signal?: AbortSignal) {
  return unwrap(await apiClient.post<ApiResponse<QuoteLine[]>>(
    '/checkout/cart-lines', { items: toRequestItems(items) }, { signal }))
}

export async function previewCheckout(selection: CheckoutSelection, signal?: AbortSignal) {
  return unwrap(await apiClient.post<ApiResponse<CheckoutQuote>>('/checkout/preview', {
    items: toRequestItems(selection.items),
    voucherCode: selection.voucherCode || null,
    shippingMethod: selection.shippingMethod,
    paymentMethod: selection.paymentMethod ?? null,
  }, { signal }))
}

export async function fetchLastRecipient(signal?: AbortSignal) {
  const response = await apiClient.get<ApiResponse<Recipient>>('/checkout/last-recipient', { signal })
  return response.data.data
}

export async function placeOrder(
  selection: Required<CheckoutSelection>, recipient: Recipient, expectedFinalTotal: number, idempotencyKey: string) {
  return unwrap(await apiClient.post<ApiResponse<PlaceOrderResult>>('/checkout/place-order', {
    items: toRequestItems(selection.items),
    voucherCode: selection.voucherCode || null,
    shippingMethod: selection.shippingMethod,
    paymentMethod: selection.paymentMethod,
    recipient: { ...recipient, note: recipient.note?.trim() || null },
    expectedFinalTotal,
  }, { headers: { 'Idempotency-Key': idempotencyKey } }))
}

export function errorMessage(error: unknown) {
  if (axios.isCancel(error)) return ''
  if (axios.isAxiosError(error)) {
    if (!error.response) return 'Không kết nối được máy chủ. Hãy kiểm tra API đang chạy.'
    const title = error.response.data?.title
    if (typeof title === 'string' && title) return title
    if (error.response.status === 401) return 'Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.'
  }
  return error instanceof Error ? error.message : 'Đã xảy ra lỗi. Vui lòng thử lại.'
}

/** true khi máy chủ đã phản hồi (4xx/5xx): thao tác chắc chắn không tạo đơn, được phép dùng khóa mới. */
export const hasServerResponse = (error: unknown) => axios.isAxiosError(error) && !!error.response

export const newIdempotencyKey = () =>
  typeof crypto !== 'undefined' && 'randomUUID' in crypto
    ? crypto.randomUUID()
    : `${Date.now().toString(36)}-${Math.random().toString(36).slice(2)}`
