'use client'

import { ChevronRight, PackageCheck, ShieldCheck, Cpu } from 'lucide-react'
import { useEffect, useState } from 'react'
import Link from 'next/link'
import { useParams } from 'next/navigation'
import { apiClient } from '@/shared/apiClient'
import { ProductImage } from '@/shared/ProductImage'
import { AddonSelector } from '@/features/build-pc/AddonSelector'
import type { ApiResponse, Product } from '@/shared/types'

type Specifications = { vendor?: string; specifications?: Record<string, unknown>; images?: string[] }

export function ProductDetailPage() {
  const { id } = useParams()
  const [product, setProduct] = useState<Product | null>(null); const [error, setError] = useState('')
  const [image, setImage] = useState<string | null>(null)
  useEffect(() => {
    const controller = new AbortController(); setProduct(null); setError('')
    apiClient.get<ApiResponse<Product>>(`/products/${id}`, { signal: controller.signal })
      .then(response => { setProduct(response.data.data); setImage(response.data.data?.imageUrl ?? null) })
      .catch(() => { if (!controller.signal.aborted) setError('Không tìm thấy sản phẩm hoặc máy chủ chưa sẵn sàng.') })
    return () => controller.abort()
  }, [id])
  if (error) return <p role="alert" className="mx-auto max-w-7xl px-4 py-16 text-center text-red-700">{error}</p>
  if (!product) return <p className="mx-auto max-w-7xl px-4 py-16 text-center text-slate-500">Đang tải sản phẩm...</p>
  let details: Specifications = {}
  try { const parsed = JSON.parse(product.specsJson ?? '{}'); if (parsed && typeof parsed === 'object') details = parsed } catch { /* Keep rendering the product if older metadata is unavailable. */ }
  const images = [...new Set([product.imageUrl, ...(Array.isArray(details.images) ? details.images.filter(i => typeof i === 'string') : [])].filter((i): i is string => !!i))]
  const specifications = Object.entries(details.specifications ?? {}).filter(([, value]) => ['string', 'number', 'boolean'].includes(typeof value))
  const type = product.productType === 'Laptop' ? 'Laptop' : product.productType === 'Phone' ? 'Điện thoại' : 'Thiết bị & linh kiện'
  return <section className="mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-8">
    <nav className="mb-6 flex items-center gap-2 text-sm text-slate-400" aria-label="Đường dẫn"><Link href="/" className="hover:text-blue-700">Trang chủ</Link><ChevronRight size={14} /><span>{type}</span></nav>
    <div className="grid items-start gap-8 rounded-2xl border border-slate-200 bg-white p-5 sm:p-8 lg:grid-cols-2">
      <div><div className="overflow-hidden rounded-xl border border-slate-100 bg-white"><ProductImage src={image} alt={product.name} loading="eager" className="aspect-square w-full object-contain p-6 sm:p-10" /></div>
        <div className="mt-4 flex flex-wrap gap-3">{images.map((url, index) => <button key={url} onClick={() => setImage(url)} aria-label={`Xem ảnh sản phẩm ${index + 1}`} aria-pressed={url === image} className={`h-20 w-20 overflow-hidden rounded-lg border-2 bg-white p-1 ${url === image ? 'border-blue-600' : 'border-slate-100 hover:border-slate-300'}`}><ProductImage src={url} alt={`Ảnh ${index + 1}`} className="h-full w-full object-contain" /></button>)}</div>
      </div>
      <div className="py-2"><div className="mb-4 flex flex-wrap gap-2"><span className="rounded-full bg-blue-50 px-3 py-1 text-xs font-semibold text-blue-700">{type}</span>{details.vendor && <span className="rounded-full bg-slate-100 px-3 py-1 text-xs font-semibold text-slate-600">{details.vendor}</span>}</div>
        <h1 className="text-2xl leading-snug font-bold tracking-tight text-slate-900 sm:text-3xl">{product.name}</h1>
        <p className="mt-3 text-sm text-slate-400">Mã sản phẩm: {product.sku ?? `SP-${product.id}`}</p>
        <div className="my-6 rounded-xl bg-slate-50 p-5"><p className="text-sm text-slate-500">Giá bán</p><p className="mt-1 text-3xl font-bold tracking-tight text-orange-600">{new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(product.basePrice)}</p></div>
        <p className={`flex items-center gap-2 text-sm font-medium ${product.stockQuantity > 0 ? 'text-emerald-700' : 'text-amber-700'}`}><PackageCheck size={18} />{product.stockQuantity > 0 ? `Còn ${product.stockQuantity} sản phẩm trong kho` : 'Liên hệ để kiểm tra và cập nhật tồn kho'}</p>
        <AddonSelector product={product} />
        <div className="mt-6 border-t border-slate-100 pt-6"><h2 className="mb-3 flex items-center gap-2 font-semibold text-slate-900"><Cpu size={18} />Thông tin nổi bật</h2>{specifications.length ? <ul className="space-y-3 text-sm leading-6 text-slate-600">{specifications.slice(0, 5).map(([key, value]) => <li key={key}><span className="font-medium text-slate-800">{key}:</span> {String(value)}</li>)}</ul> : <p className="text-sm leading-6 text-slate-500">Thông số chi tiết đang được cập nhật.</p>}</div>
        <Link href="/login" className="mt-7 inline-flex w-full justify-center rounded-xl bg-blue-700 px-6 py-3.5 text-sm font-bold text-white hover:bg-blue-800">Đăng nhập để được hỗ trợ</Link>
        <p className="mt-4 flex items-center justify-center gap-2 text-xs text-slate-400"><ShieldCheck size={15} />Kiểm tra cấu hình và tình trạng sản phẩm trước khi mua</p>
      </div>
    </div>
    {specifications.length > 0 && <section className="mt-8 overflow-hidden rounded-2xl border border-slate-200 bg-white"><h2 className="border-b border-slate-200 px-6 py-5 text-lg font-bold text-slate-900">Thông số kỹ thuật</h2><dl className="divide-y divide-slate-100">{specifications.map(([key, value], i) => <div key={key} className={`grid gap-2 px-6 py-4 text-sm leading-6 sm:grid-cols-[220px_1fr] ${i % 2 === 0 ? 'bg-slate-50/60' : ''}`}><dt className="font-medium text-slate-600">{key}</dt><dd className="break-words text-slate-800">{String(value)}</dd></div>)}</dl></section>}
  </section>
}
