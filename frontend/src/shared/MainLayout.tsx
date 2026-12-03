import { useEffect, useState } from 'react'
import { Link, Outlet, useSearchParams } from 'react-router-dom'
import { Cpu, LogOut, Search, UserRound } from 'lucide-react'
import { CartLink } from '@/features/checkout/CartLink'
import { useAuth } from './useAuth'

export function MainLayout() {
  const { user, logout } = useAuth()
  const [searchParams, setSearchParams] = useSearchParams()
  const searchQuery = searchParams.get('q') ?? ''
  const [search, setSearch] = useState(searchQuery)

  useEffect(() => setSearch(searchQuery), [searchQuery])
  useEffect(() => {
    const query = search.trim()
    if (query === searchQuery) return
    const timer = window.setTimeout(() => {
      const next = new URLSearchParams(searchParams)
      if (query) next.set('q', query)
      else next.delete('q')
      setSearchParams(next, { replace: true })
    }, 250)
    return () => window.clearTimeout(timer)
  }, [search, searchParams, searchQuery, setSearchParams])

  return <div className="min-h-screen bg-slate-50 text-slate-900">
    <header className="border-b border-slate-200 bg-white">
      <div className="mx-auto flex max-w-7xl flex-wrap items-center gap-4 px-4 py-4 sm:px-5">
        <Link to="/" className="flex shrink-0 items-center gap-2 text-xl font-bold text-blue-700"><Cpu />ElectroShop</Link>
        <nav aria-label="Điều hướng chính" className="flex flex-wrap items-center gap-x-4 gap-y-2 text-sm font-semibold text-slate-700">
          <Link to="/" className="hover:text-blue-700">Sản phẩm</Link>
          <Link to="/build-pc" className="hover:text-blue-700">Build PC</Link>
          {user?.role === 'Admin' && <Link to="/admin" className="text-blue-700 hover:text-blue-800">Quản trị</Link>}
          <Link to="/orders" className="hover:text-blue-700">Đơn hàng của tôi</Link>
        </nav>
        <form onSubmit={event => event.preventDefault()} className="order-last flex w-full min-w-0 items-center gap-2 rounded-lg bg-slate-100 px-3 sm:order-none sm:max-w-sm sm:flex-1">
          <Search size={16} className="shrink-0 text-slate-400" />
          <input name="q" value={search} onChange={event => setSearch(event.target.value)} aria-label="Tìm sản phẩm" placeholder="Tìm sản phẩm..." className="w-full bg-transparent py-2.5 text-sm outline-none" />
        </form>
        <div className="ml-auto flex shrink-0 items-center gap-3">
          <CartLink />
          {user
            ? <div className="flex max-w-48 items-center gap-2 rounded-xl border border-blue-100 bg-blue-50 px-3 py-2 text-sm font-semibold text-blue-900" title={user.fullName}>
                <span className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full bg-blue-700 text-white"><UserRound size={17} /></span>
                <span className="truncate">{user.fullName}</span>
              </div>
            : <Link to="/login" className="rounded-xl bg-blue-700 px-4 py-2.5 text-sm font-bold text-white transition hover:bg-blue-800">Đăng nhập</Link>}
        </div>
      </div>
    </header>
    <main><Outlet /></main>
    <footer className="mt-12 border-t border-slate-200 p-6 text-center text-sm text-slate-500">ElectroShop · Dự án học tập</footer>
    {user && <button type="button" onClick={logout} title="Đăng xuất" aria-label="Đăng xuất"
      className="fixed bottom-4 left-4 z-40 inline-flex items-center gap-2 rounded-xl border border-slate-200 bg-white px-4 py-3 text-sm font-bold text-slate-700 shadow-lg transition hover:border-red-200 hover:bg-red-50 hover:text-red-700">
      <LogOut size={17} /><span>Đăng xuất</span>
    </button>}
  </div>
}
