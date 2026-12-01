import axios from 'axios'
import { apiClient } from '@/shared/apiClient'
import type { ApiResponse } from '@/shared/types'

export async function read<T>(path: string, signal?: AbortSignal): Promise<T> {
  const response = await apiClient.get<ApiResponse<T>>('/admin/' + path, { signal })
  if (response.data.data === null) throw new Error('Không nhận được dữ liệu từ máy chủ.')
  return response.data.data
}
export function errorMessage(error: unknown): string {
  if (axios.isAxiosError(error)) {
    if (!error.response) return 'Không kết nối được API. Kiểm tra backend ở cổng 5247.'
    if (error.response.status === 401) return 'Phiên đăng nhập hết hạn. Vui lòng đăng nhập lại.'
    if (error.response.status === 403) return 'Tài khoản không có quyền quản trị.'
    if (error.response.status === 413) return 'Ảnh vượt quá dung lượng cho phép. Vui lòng chọn ảnh dưới 6 MB.'
    return error.response.data?.title ?? error.response.data?.message ?? 'Không thể thực hiện. Vui lòng thử lại.'
  }
  return error instanceof Error ? error.message : 'Đã xảy ra lỗi.'
}
export async function downloadReport(format: 'excel' | 'pdf', from: string, to: string) {
  try {
    const response = await apiClient.get('/admin/reports/export', { params: { format, from, to }, responseType: 'blob' })
    const blob = new Blob([response.data], { type: String(response.headers['content-type'] ?? 'application/octet-stream') })
    const url = URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = `electroshop-${from}-${to}.${format === 'excel' ? 'xlsx' : 'pdf'}`
    document.body.appendChild(link); link.click(); link.remove()
    setTimeout(() => URL.revokeObjectURL(url), 1000)
  } catch (error) {
    if (axios.isAxiosError(error) && error.response?.data instanceof Blob) {
      try { const data = JSON.parse(await error.response.data.text()); throw new Error(data.title ?? 'Không thể xuất báo cáo.', { cause: error }) }
      catch (parsedError) { if (parsedError instanceof SyntaxError) throw new Error('Không thể xuất báo cáo.', { cause: parsedError }); throw parsedError }
    }
    throw error
  }
}
