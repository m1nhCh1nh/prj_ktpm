import { useEffect, useState } from 'react'
import { Link, Outlet, useSearchParams } from 'react-router-dom'
import { Cpu, Search } from 'lucide-react'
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
      <div className="mx-auto flex max-w-7xl flex-wrap items-center gap-5 px-5 py-5">
        <Link to="/" className="flex items-center gap-2 text-xl font-bold text-blue-700"><Cpu />ElectroShop</Link>
        <Link to="/">Sản phẩm</Link>
        <Link to="/build-pc">Build PC</Link>
        <Link to="/admin" className="text-blue-700">Quản trị</Link>
        <CartLink />
        <Link to="/orders">Đơn hàng của tôi</Link>
        <form onSubmit={event => event.preventDefault()} className="order-last flex w-full items-center gap-2 rounded-lg bg-slate-100 px-3 sm:order-none sm:ml-auto sm:max-w-sm sm:flex-1"><Search size={16} className="text-slate-400" /><input name="q" value={search} onChange={event => setSearch(event.target.value)} aria-label="Tìm sản phẩm" placeholder="Tìm sản phẩm..." className="w-full bg-transparent py-2.5 text-sm outline-none" /></form>
        <div className="ml-auto">{user ? <button onClick={logout}>Đăng xuất · {user.fullName}</button> : <Link to="/login">Đăng nhập</Link>}</div>
      </div>
    </header>
    <main><Outlet /></main>
    <footer className="mt-12 border-t border-slate-200 p-6 text-center text-sm text-slate-500">ElectroShop · Dự án học tập</footer>
  </div>
}
