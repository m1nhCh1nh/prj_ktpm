import { apiClient } from '@/shared/apiClient'
import type { ApiResponse } from '@/shared/types'
import type {
  AddonOption, PcBuildPreview, PcBuildSelection, PcBuildSlot, PcPart, ProductPriceQuote, SavedPcBuild, SlotKey,
} from './types'

const data = <T,>(response: { data: ApiResponse<T> }) => {
  if (response.data.data === null) throw new Error(response.data.message ?? 'Máy chủ không trả dữ liệu.')
  return response.data.data
}

export const buildPcApi = {
  slots: (signal?: AbortSignal) => apiClient.get<ApiResponse<PcBuildSlot[]>>('/build-pc/slots', { signal }).then(data),
  parts: (slot: SlotKey, signal?: AbortSignal) =>
    apiClient.get<ApiResponse<PcPart[]>>('/build-pc/parts', { params: { slot }, signal }).then(data),
  preview: (selection: PcBuildSelection, signal?: AbortSignal) =>
    apiClient.post<ApiResponse<PcBuildPreview>>('/build-pc/preview', selection, { signal }).then(data),
  suggest: (profile: 'office' | 'gaming') =>
    apiClient.get<ApiResponse<PcBuildPreview>>('/build-pc/suggest', { params: { profile } }).then(data),
  myBuilds: (signal?: AbortSignal) => apiClient.get<ApiResponse<SavedPcBuild[]>>('/build-pc/builds', { signal }).then(data),
  save: (buildName: string, selection: PcBuildSelection) =>
    apiClient.post<ApiResponse<SavedPcBuild>>('/build-pc/builds', { buildName, selection }).then(data),
  remove: (id: number) => apiClient.delete(`/build-pc/builds/${id}`),
  addons: (productId: number, signal?: AbortSignal) =>
    apiClient.get<ApiResponse<AddonOption[]>>(`/product-addons/${productId}`, { signal }).then(data),
  quote: (productId: number, addonCodes: string[], signal?: AbortSignal) =>
    apiClient.post<ApiResponse<ProductPriceQuote>>('/product-addons/quote', { productId, addonCodes }, { signal }).then(data),
}

export const formatVnd = (value: number) =>
  new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND', maximumFractionDigits: 0 }).format(value)

/** Lấy thông báo lỗi tiếng Việt từ Problem Details của API. */
export function errorMessage(error: unknown, fallback: string) {
  const response = (error as { response?: { data?: { title?: string; errors?: Record<string, string[]> } } }).response
  const firstFieldError = response?.data?.errors ? Object.values(response.data.errors).flat()[0] : undefined
  return firstFieldError ?? response?.data?.title ?? fallback
}
