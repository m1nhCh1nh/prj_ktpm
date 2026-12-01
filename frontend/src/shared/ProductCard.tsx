import { ArrowUpRight, PackageCheck } from 'lucide-react'
import { Link } from 'react-router-dom'
import type { Product } from './types'
import { ProductImage } from './ProductImage'

const formatPrice = (price: number) =>
  new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(price)

export function ProductCard({ product }: { product: Product }) {
  return (
    <article className="group overflow-hidden rounded-2xl border border-slate-200 bg-white transition hover:-translate-y-1 hover:border-blue-200 hover:shadow-xl hover:shadow-slate-200/70">
      <Link to={`/products/${product.id}`} className="block">
        <div className="relative aspect-[4/3] overflow-hidden bg-slate-100">
          <ProductImage
            src={product.imageUrl}
            alt={product.name}
            className="h-full w-full bg-white object-contain p-5 transition duration-300 group-hover:scale-105"
          />
          <span className="absolute left-3 top-3 rounded-full bg-white/90 px-3 py-1 text-xs font-bold text-slate-700">{product.productType}</span>
        </div>
        <div className="p-4">
          <h3 className="line-clamp-2 min-h-12 font-bold leading-6 text-slate-800 group-hover:text-blue-700">{product.name}</h3>
          <p className="mt-3 text-lg font-black text-blue-700">{formatPrice(product.basePrice)}</p>
          <div className="mt-4 flex items-center justify-between border-t border-slate-100 pt-3 text-xs text-slate-500">
            <span className="flex items-center gap-1"><PackageCheck size={15} />{product.stockQuantity > 0 ? `Còn ${product.stockQuantity}` : 'Kiểm tra tồn kho'}</span>
            <span className="flex items-center gap-1 font-semibold text-blue-700">Xem chi tiết <ArrowUpRight size={14} /></span>
          </div>
        </div>
      </Link>
    </article>
  )
}
