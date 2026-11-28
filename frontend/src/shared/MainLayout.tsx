import { Cpu, Search, ShoppingBag, UserRound } from 'lucide-react'
import { Link, NavLink, Outlet } from 'react-router-dom'
import { useAuth } from './useAuth'

export function MainLayout() {
  const { user, logout } = useAuth()

  return (
    <div className="min-h-screen bg-slate-50 text-slate-900">
      <div className="bg-slate-950 text-center text-xs font-medium tracking-wide text-white">
        <p className="px-4 py-2">Giao hàng toàn quốc · Hỗ trợ kỹ thuật tận tâm · Bảo hành chính hãng</p>
      </div>
      <header className="sticky top-0 z-20 border-b border-slate-200 bg-white/95 backdrop-blur">
        <div className="mx-auto flex max-w-7xl items-center gap-6 px-4 py-4 sm:px-6 lg:px-8">
          <Link to="/" className="flex shrink-0 items-center gap-2 text-xl font-black tracking-tight text-blue-700">
            <span className="rounded-xl bg-blue-700 p-2 text-white"><Cpu size={21} /></span>
            ElectroShop
          </Link>
          <nav className="hidden items-center gap-6 text-sm font-semibold text-slate-600 md:flex">
            <NavLink to="/" className={({ isActive }) => isActive ? 'text-blue-700' : 'hover:text-blue-700'}>Trang chủ</NavLink>
            <a href="/#san-pham" className="hover:text-blue-700">Sản phẩm</a>
            <Link to="/build-pc" className="hover:text-blue-700">Build PC</Link>
          </nav>
          <form action="/" className="ml-auto hidden max-w-md flex-1 items-center rounded-xl bg-slate-100 px-3 sm:flex">
            <Search size={18} className="text-slate-400" />
            <input name="q" placeholder="Tìm laptop, điện thoại..." className="w-full bg-transparent px-3 py-2.5 text-sm outline-none" />
          </form>
          <Link to="/checkout" aria-label="Giỏ hàng" className="relative rounded-xl p-2.5 text-slate-600 hover:bg-slate-100">
            <ShoppingBag size={21} />
          </Link>
          {user ? (
            <div className="flex items-center gap-3 text-sm">
              <span className="hidden text-slate-600 lg:inline">Xin chào, {user.fullName}</span>
              <button onClick={logout} className="font-semibold text-blue-700 hover:text-blue-900">Đăng xuất</button>
            </div>
          ) : (
            <Link to="/login" className="flex items-center gap-2 rounded-xl bg-blue-700 px-4 py-2.5 text-sm font-bold text-white hover:bg-blue-800">
              <UserRound size={17} /> Đăng nhập
            </Link>
          )}
        </div>
      </header>
      <main className="min-h-[65vh]"><Outlet /></main>
      <footer className="mt-16 bg-slate-950 text-slate-300">
        <div className="mx-auto grid max-w-7xl gap-8 px-4 py-12 sm:grid-cols-2 sm:px-6 lg:grid-cols-4 lg:px-8">
          <div className="sm:col-span-2">
            <p className="mb-3 text-xl font-black text-white">ElectroShop</p>
            <p className="max-w-md text-sm leading-6 text-slate-400">Cửa hàng thiết bị điện tử dành cho học tập, công việc và giải trí. Tư vấn đúng nhu cầu, đồng hành sau mua hàng.</p>
          </div>
          <div><p className="mb-3 font-bold text-white">Hỗ trợ khách hàng</p><p className="text-sm leading-7 text-slate-400">Chính sách bảo hành<br />Hướng dẫn mua hàng<br />Liên hệ hỗ trợ</p></div>
          <div><p className="mb-3 font-bold text-white">Liên hệ</p><p className="text-sm leading-7 text-slate-400">Hotline: 1900 0000<br />Email: support@electroshop.local</p></div>
        </div>
        <div className="border-t border-slate-800 py-4 text-center text-xs text-slate-500">© {new Date().getFullYear()} ElectroShop · Dự án học tập</div>
      </footer>
    </div>
  )
}
