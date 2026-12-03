import { ShoppingCart } from 'lucide-react'
import { Link } from 'react-router-dom'
import { useCart } from './cartStore'

/** Biểu tượng giỏ hàng + số lượng, TV1 đặt trên header. */
export function CartLink() {
  const { count } = useCart()
  return <Link to="/cart" aria-label={`Giỏ hàng, ${count} sản phẩm`} className="relative inline-flex items-center gap-2 rounded-xl border border-orange-200 bg-orange-50 px-3 py-2.5 font-bold text-orange-800 shadow-sm transition hover:border-orange-300 hover:bg-orange-100">
    <ShoppingCart size={20} />
    <span className="hidden text-sm sm:inline">Giỏ hàng</span>
    {count > 0 && <span className="absolute -right-2 -top-2 min-w-5 rounded-full bg-red-600 px-1.5 text-center text-[11px] leading-5 font-bold text-white shadow">{count > 99 ? '99+' : count}</span>}
  </Link>
}
