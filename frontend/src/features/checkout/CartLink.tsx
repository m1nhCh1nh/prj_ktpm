'use client'

import { ShoppingCart } from 'lucide-react'
import Link from 'next/link'
import { useCart } from './cartStore'

/** Biểu tượng giỏ hàng + số lượng, TV1 đặt trên header. */
export function CartLink() {
  const { count } = useCart()
  return <Link href="/cart" aria-label={`Giỏ hàng, ${count} sản phẩm`} className="relative inline-flex items-center gap-1.5 text-slate-700 hover:text-blue-700">
    <ShoppingCart size={21} />
    {count > 0 && <span className="absolute -top-2 -right-3 min-w-5 rounded-full bg-orange-600 px-1.5 text-center text-[11px] leading-5 font-bold text-white">{count > 99 ? '99+' : count}</span>}
  </Link>
}
