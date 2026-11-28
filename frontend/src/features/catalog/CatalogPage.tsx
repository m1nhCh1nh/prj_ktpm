'use client'

import { ArrowRight, BadgeCheck, Headphones, Truck } from 'lucide-react'
import { useEffect, useState, type ReactNode } from 'react'
import { useSearchParams } from 'next/navigation'
import { apiClient } from '@/shared/apiClient'
import { ProductCard } from '@/shared/ProductCard'
import type { ApiResponse, Category, Product } from '@/shared/types'
import { ProductImage } from '@/shared/ProductImage'

export function CatalogPage() {
  const searchParams = useSearchParams()
  const query = searchParams.get('q')?.trim() ?? ''
  const [products, setProducts] = useState<Product[]>([])
  const [categories, setCategories] = useState<Category[]>([])
  const [selectedCategory, setSelectedCategory] = useState<number | null>(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    let active = true
    const loadCatalog = async () => {
      setLoading(true)
      setError('')
      try {
        const [productsResponse, categoriesResponse] = await Promise.all([
          apiClient.get<ApiResponse<Product[]>>('/products', {
            params: {
              ...(selectedCategory === null ? {} : { categoryId: selectedCategory }),
              ...(query ? { q: query } : {}),
            },
          }),
          apiClient.get<ApiResponse<Category[]>>('/categories/tree'),
        ])
        if (active) {
          setProducts(productsResponse.data.data ?? [])
          setCategories(categoriesResponse.data.data ?? [])
        }
      } catch {
        if (active) setError('Chưa kết nối được máy chủ. Hãy kiểm tra API đang chạy và tải lại trang.')
      } finally {
        if (active) setLoading(false)
      }
    }

    void loadCatalog()
    return () => { active = false }
  }, [query, selectedCategory])

  const allCategories = categories.flatMap((category) => [
    category,
    ...category.children,
  ])

  return (
    <>
      <section className="overflow-hidden bg-slate-950">
        <div className="mx-auto grid max-w-7xl items-center gap-8 px-4 py-14 sm:px-6 md:grid-cols-[1.1fr_0.9fr] md:py-20 lg:px-8">
          <div className="relative z-10">
            <span className="inline-flex rounded-full border border-blue-400/30 bg-blue-400/10 px-3 py-1.5 text-xs font-bold uppercase tracking-[0.18em] text-blue-300">Công nghệ cho mọi ngày</span>
            <h1 className="mt-5 max-w-xl text-4xl font-black leading-tight tracking-tight text-white sm:text-5xl">Nâng tầm trải nghiệm <span className="text-blue-400">công nghệ</span> của bạn</h1>
            <p className="mt-5 max-w-lg text-base leading-7 text-slate-300">Chọn thiết bị phù hợp, nhận tư vấn từ đội ngũ am hiểu và an tâm sử dụng với chính sách hậu mãi rõ ràng.</p>
            <a href="#san-pham" className="mt-8 inline-flex items-center gap-2 rounded-xl bg-blue-600 px-5 py-3 font-bold text-white transition hover:bg-blue-500">Khám phá sản phẩm <ArrowRight size={18} /></a>
          </div>
          <div className="relative">
            <div className="absolute -inset-8 rounded-full bg-blue-600/20 blur-3xl" />
            <ProductImage src={products[0]?.imageUrl} alt={products[0]?.name ?? 'Thiết bị công nghệ tại ElectroShop'} className="relative aspect-[4/3] w-full rounded-3xl border border-white/10 bg-white object-contain p-8 shadow-2xl" loading="eager" />
            <div className="absolute -bottom-4 left-4 rounded-2xl bg-white p-4 shadow-xl sm:left-8">
              <p className="text-xs font-semibold text-slate-500">Tư vấn tận tâm</p>
              <p className="mt-1 text-lg font-black text-slate-900">Chọn đúng, dùng bền</p>
            </div>
          </div>
        </div>
      </section>

      <section className="mx-auto grid max-w-7xl gap-3 px-4 py-7 sm:grid-cols-3 sm:px-6 lg:px-8">
        <Benefit icon={<Truck size={20} />} title="Giao hàng toàn quốc" detail="Đóng gói cẩn thận, theo dõi đơn dễ dàng" />
        <Benefit icon={<BadgeCheck size={20} />} title="Sản phẩm chính hãng" detail="Nguồn gốc rõ ràng, bảo hành minh bạch" />
        <Benefit icon={<Headphones size={20} />} title="Luôn có người hỗ trợ" detail="Tư vấn trước và sau khi mua hàng" />
      </section>

      <section id="san-pham" className="mx-auto max-w-7xl px-4 py-10 sm:px-6 lg:px-8">
        <div className="flex flex-col justify-between gap-5 sm:flex-row sm:items-end">
          <div>
            <p className="text-sm font-bold uppercase tracking-[0.16em] text-blue-700">Danh mục nổi bật</p>
            <h2 className="mt-2 text-3xl font-black tracking-tight text-slate-900">Thiết bị dành cho bạn</h2>
          </div>
          <div className="flex flex-wrap gap-2">
            <CategoryButton active={selectedCategory === null} onClick={() => setSelectedCategory(null)}>Tất cả</CategoryButton>
            {allCategories.map((category) => (
              <CategoryButton key={category.id} active={selectedCategory === category.id} onClick={() => setSelectedCategory(category.id)}>
                {category.name}
              </CategoryButton>
            ))}
          </div>
        </div>

        {error && <p role="alert" className="mt-8 rounded-xl border border-red-200 bg-red-50 p-4 text-sm text-red-700">{error}</p>}
        {loading ? (
          <p className="py-16 text-center text-slate-500">Đang tải sản phẩm...</p>
        ) : products.length > 0 ? (
          <div className="mt-7 grid gap-5 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
            {products.map((product) => <ProductCard key={product.id} product={product} />)}
          </div>
        ) : !error ? (
          <p className="py-16 text-center text-slate-500">Danh mục này chưa có sản phẩm.</p>
        ) : null}
      </section>
    </>
  )
}

function Benefit({ icon, title, detail }: { icon: ReactNode; title: string; detail: string }) {
  return (
    <div className="flex items-center gap-3 rounded-2xl border border-slate-200 bg-white p-4">
      <span className="rounded-xl bg-blue-50 p-3 text-blue-700">{icon}</span>
      <div><p className="font-bold text-slate-800">{title}</p><p className="mt-1 text-xs text-slate-500">{detail}</p></div>
    </div>
  )
}

function CategoryButton({ active, onClick, children }: { active: boolean; onClick: () => void; children: ReactNode }) {
  return (
    <button onClick={onClick} className={`rounded-full px-4 py-2 text-sm font-semibold transition ${active ? 'bg-blue-700 text-white' : 'bg-white text-slate-600 ring-1 ring-slate-200 hover:bg-slate-100'}`}>
      {children}
    </button>
  )
}
