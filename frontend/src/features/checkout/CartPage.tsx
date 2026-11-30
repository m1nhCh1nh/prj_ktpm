'use client'

import { Minus, Plus, ShoppingBag, Trash2, TriangleAlert } from 'lucide-react'
import Link from 'next/link'
import { ProductImage } from '@/shared/ProductImage'
import { useAuth } from '@/shared/useAuth'
import { lineKey, removeItem, setQuantity, useCart } from './cartStore'
import { formatVnd } from './format'
import { OrderSummary } from './OrderSummary'
import { useCheckoutPricing } from './useCheckoutPricing'
import { VoucherBox } from './VoucherBox'

export function CartPage() {
  const { items, voucherCode, shippingMethod } = useCart()
  const { isAuthenticated, loading: authLoading } = useAuth()
  const { quote, lines, loading, error } = useCheckoutPricing({ items, voucherCode, shippingMethod }, isAuthenticated)

  if (items.length === 0) return <section className="mx-auto max-w-3xl px-5 py-20 text-center">
    <ShoppingBag size={48} className="mx-auto text-slate-300" />
    <h1 className="mt-5 text-2xl font-bold text-slate-900">Giỏ hàng của bạn đang trống</h1>
    <p className="mt-2 text-slate-500">Hãy chọn vài sản phẩm công nghệ bạn thích nhé.</p>
    <Link href="/" className="mt-7 inline-flex rounded-xl bg-blue-700 px-6 py-3 text-sm font-bold text-white hover:bg-blue-800">Tiếp tục mua sắm</Link>
  </section>

  const blocked = (lines ?? []).some(line => !line.isAvailable) || (isAuthenticated && quote !== null && !quote.canPlaceOrder)
  const guestSubtotal = (lines ?? []).filter(line => line.isAvailable).reduce((sum, line) => sum + line.lineTotal, 0)

  return <section className="mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-8">
    <h1 className="mb-6 text-2xl font-bold tracking-tight text-slate-900">Giỏ hàng <span className="text-base font-medium text-slate-400">({items.length} sản phẩm)</span></h1>
    {error && <p role="alert" className="mb-4 flex items-center gap-2 rounded-lg border border-amber-200 bg-amber-50 p-3 text-sm text-amber-800"><TriangleAlert size={16} />{error}</p>}
    <div className="grid items-start gap-6 lg:grid-cols-[1fr_380px]">
      <ul className="divide-y divide-slate-100 overflow-hidden rounded-2xl border border-slate-200 bg-white">
        {items.map((item, index) => {
          const line = lines?.[index]
          const key = lineKey(item)
          const stock = line?.stockQuantity ?? item.stockQuantity
          const maxQuantity = stock > 0 ? Math.min(stock, 99) : 99
          const unitPrice = line?.isAvailable === false ? item.unitPrice : line?.unitPrice ?? item.unitPrice
          return <li key={key} className="flex gap-4 p-4 sm:p-5">
            <Link href={`/products/${item.productId}`} className="h-24 w-24 shrink-0 overflow-hidden rounded-xl border border-slate-100 bg-white">
              <ProductImage src={line?.imageUrl ?? item.imageUrl} alt={item.name} className="h-full w-full object-contain p-2" />
            </Link>
            <div className="min-w-0 flex-1">
              <div className="flex items-start justify-between gap-3">
                <Link href={`/products/${item.productId}`} className="line-clamp-2 font-semibold text-slate-900 hover:text-blue-700">{line?.name ?? item.name}</Link>
                <button type="button" onClick={() => removeItem(key)} aria-label={`Xóa ${item.name} khỏi giỏ`} className="rounded-lg p-1.5 text-slate-400 hover:bg-red-50 hover:text-red-600"><Trash2 size={18} /></button>
              </div>
              {item.addonServicesSummary && <p className="mt-1 text-xs text-slate-500">Dịch vụ kèm: {item.addonServicesSummary} (+{formatVnd(item.addonSurcharge)})</p>}
              {line?.warning && <p role="alert" className="mt-1.5 flex items-center gap-1.5 text-xs font-medium text-amber-700"><TriangleAlert size={14} />{line.warning}</p>}
              <div className="mt-3 flex flex-wrap items-center justify-between gap-3">
                <div className="inline-flex items-center rounded-lg border border-slate-200" role="group" aria-label="Số lượng">
                  <button type="button" onClick={() => setQuantity(key, item.quantity - 1)} disabled={item.quantity <= 1} aria-label="Giảm số lượng" className="p-2 text-slate-600 hover:bg-slate-50 disabled:opacity-30"><Minus size={16} /></button>
                  <span className="min-w-10 text-center text-sm font-semibold" aria-live="polite">{item.quantity}</span>
                  <button type="button" onClick={() => setQuantity(key, item.quantity + 1)} disabled={item.quantity >= maxQuantity} aria-label="Tăng số lượng" className="p-2 text-slate-600 hover:bg-slate-50 disabled:opacity-30"><Plus size={16} /></button>
                </div>
                <div className="text-right"><p className="text-xs text-slate-400">{formatVnd(unitPrice)} × {item.quantity}</p><p className="font-bold text-orange-600">{formatVnd(unitPrice * item.quantity)}</p></div>
              </div>
            </div>
          </li>
        })}
      </ul>
      <aside className="space-y-5 rounded-2xl border border-slate-200 bg-white p-5 lg:sticky lg:top-6">
        <h2 className="font-bold text-slate-900">Tóm tắt đơn hàng</h2>
        <VoucherBox code={voucherCode} result={quote?.voucher ?? null} loading={loading} authenticated={isAuthenticated} next="/cart" />
        {isAuthenticated && quote ? <OrderSummary quote={quote} loading={loading} />
          : <div className="flex items-baseline justify-between border-t border-slate-200 pt-4"><span className="font-semibold text-slate-900">Tạm tính</span><span className="text-2xl font-bold text-orange-600">{formatVnd(guestSubtotal)}</span></div>}
        {!isAuthenticated && !authLoading && <p className="text-xs text-slate-500">VAT và phí vận chuyển sẽ được tính ở bước thanh toán.</p>}
        {isAuthenticated || authLoading
          ? <Link href="/checkout" aria-disabled={blocked} className={`block rounded-xl px-6 py-3.5 text-center text-sm font-bold text-white ${blocked ? 'pointer-events-none bg-slate-300' : 'bg-blue-700 hover:bg-blue-800'}`}>Tiến hành thanh toán</Link>
          : <Link href="/login?next=/checkout" className="block rounded-xl bg-blue-700 px-6 py-3.5 text-center text-sm font-bold text-white hover:bg-blue-800">Đăng nhập để thanh toán</Link>}
        {blocked && <p className="text-xs text-amber-700">Vui lòng xử lý các sản phẩm đang có cảnh báo (xóa hoặc giảm số lượng) trước khi thanh toán.</p>}
        <Link href="/" className="block text-center text-sm font-medium text-slate-500 hover:text-blue-700">← Tiếp tục mua sắm</Link>
      </aside>
    </div>
  </section>
}
