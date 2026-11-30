'use client'

import { Check, ShoppingCart } from 'lucide-react'
import Link from 'next/link'
import { useState } from 'react'
import type { Product } from '@/shared/types'
import { addToCart } from './cartStore'

/** Nút dùng ở trang chi tiết sản phẩm (TV1 nhúng). TV2 có thể truyền `addon` từ AddonSelector. */
export function AddToCartButton({ product, addon }: { product: Product; addon?: { surcharge: number; summary: string } }) {
  const [added, setAdded] = useState(false)
  const soldOut = product.stockQuantity <= 0
  return <div className="mt-7 space-y-3">
    <button type="button" disabled={soldOut} onClick={() => { addToCart(product, 1, addon); setAdded(true) }}
      className="inline-flex w-full items-center justify-center gap-2 rounded-xl bg-blue-700 px-6 py-3.5 text-sm font-bold text-white transition hover:bg-blue-800 disabled:cursor-not-allowed disabled:bg-slate-300">
      {added ? <Check size={18} /> : <ShoppingCart size={18} />}{soldOut ? 'Tạm hết hàng' : added ? 'Đã thêm vào giỏ hàng' : 'Thêm vào giỏ hàng'}
    </button>
    {added && <Link href="/cart" className="block text-center text-sm font-semibold text-blue-700 hover:underline">Xem giỏ hàng và thanh toán →</Link>}
  </div>
}
