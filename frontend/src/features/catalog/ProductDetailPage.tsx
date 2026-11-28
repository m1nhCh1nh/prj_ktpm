import { ArrowLeft, PackageCheck } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { apiClient } from '@/shared/apiClient'
import type { ApiResponse, Product } from '@/shared/types'

export function ProductDetailPage() {
  const { id } = useParams()
  const [product, setProduct] = useState<Product | null>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    let active = true
    const loadProduct = async () => {
      try {
        const response = await apiClient.get<ApiResponse<Product>>(`/products/${id}`)
        if (active) setProduct(response.data.data)
      } catch {
        if (active) setError('Không tìm thấy sản phẩm hoặc máy chủ chưa sẵn sàng.')
      }
    }
    void loadProduct()
    return () => { active = false }
  }, [id])

  if (error) return <p role="alert" className="mx-auto max-w-7xl px-4 py-16 text-center text-red-700">{error}</p>
  if (!product) return <p className="mx-auto max-w-7xl px-4 py-16 text-center text-slate-500">Đang tải sản phẩm...</p>

  return (
    <section className="mx-auto max-w-7xl px-4 py-10 sm:px-6 lg:px-8">
      <Link to="/" className="inline-flex items-center gap-2 text-sm font-semibold text-slate-500 hover:text-blue-700"><ArrowLeft size={16} /> Quay lại danh sách</Link>
      <div className="mt-7 grid gap-10 md:grid-cols-2">
        <img src={product.imageUrl ?? 'https://placehold.co/800x600?text=ElectroShop'} alt={product.name} className="aspect-[4/3] w-full rounded-3xl bg-slate-100 object-cover" />
        <div className="py-3">
          <p className="text-sm font-bold uppercase tracking-widest text-blue-700">{product.productType}</p>
          <h1 className="mt-3 text-3xl font-black leading-tight text-slate-900">{product.name}</h1>
          <p className="mt-5 text-3xl font-black text-blue-700">{new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(product.basePrice)}</p>
          <p className="mt-5 flex items-center gap-2 text-sm font-semibold text-emerald-700"><PackageCheck size={18} /> {product.stockQuantity > 0 ? `Còn ${product.stockQuantity} sản phẩm` : 'Tạm hết hàng'}</p>
          <p className="mt-7 leading-7 text-slate-600">Sản phẩm được ElectroShop tuyển chọn với thông tin và chính sách bảo hành rõ ràng. Liên hệ đội ngũ tư vấn để được hỗ trợ lựa chọn phù hợp.</p>
          <Link to="/login" className="mt-8 inline-flex rounded-xl bg-blue-700 px-6 py-3 font-bold text-white hover:bg-blue-800">Liên hệ tư vấn</Link>
        </div>
      </div>
    </section>
  )
}
