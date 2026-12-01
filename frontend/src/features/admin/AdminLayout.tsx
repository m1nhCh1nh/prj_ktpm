import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { Outlet, useLocation, useNavigate } from 'react-router-dom'
import { Zap, LayoutDashboard, Package, ShoppingBag, FolderTree, Users, Ticket, FileText, LogOut, PanelLeftClose, PanelLeftOpen, Menu, Search, X, Store, ChevronDown } from 'lucide-react'
import { useAuth } from '@/shared/useAuth'

const navigation = [
  ['/admin', 'Tổng quan', LayoutDashboard, 'overview'], ['/admin/products', 'Sản phẩm', Package, 'management'],
  ['/admin/categories', 'Danh mục', FolderTree, 'management'], ['/admin/orders', 'Đơn hàng', ShoppingBag, 'management'],
  ['/admin/users', 'Tài khoản', Users, 'management'], ['/admin/vouchers', 'Voucher', Ticket, 'management'],
  ['/admin/reports', 'Báo cáo', FileText, 'reports'],
] as const

export function AdminLayout() {
  const { user, loading, logout } = useAuth(); const { pathname, search: locationSearch } = useLocation(); const navigate = useNavigate()
  const [collapsed, setCollapsed] = useState(false); const [mobileOpen, setMobileOpen] = useState(false)
  const [search, setSearch] = useState(''); const [searchOpen, setSearchOpen] = useState(false)
  useEffect(() => { if (!loading && !user) navigate('/login?next=' + encodeURIComponent(pathname + locationSearch), { replace: true }) }, [loading, user, pathname, locationSearch, navigate])
  useEffect(() => { setMobileOpen(false); setSearchOpen(false) }, [pathname])
  if (loading || !user) return <main className="flex min-h-screen items-center justify-center bg-zinc-50"><div className="text-center"><span className="mx-auto mb-4 block h-7 w-7 animate-spin rounded-full border-2 border-zinc-200 border-t-zinc-800" /><p className="text-sm text-zinc-500">Đang kiểm tra phiên đăng nhập...</p></div></main>
  if (user.role !== 'Admin') return <main className="mx-auto max-w-lg p-8"><h1 className="text-2xl font-bold">Không có quyền truy cập</h1><p className="my-4">Khu vực này dành cho quản trị viên.</p><Link to="/" className="underline">Về cửa hàng</Link></main>
  const initials = user.fullName.split(' ').map(word => word[0]).slice(-2).join('').toUpperCase()
  const current = navigation.find(([href]) => href === pathname)?.[1] ?? 'Quản trị'
  const searchResults = navigation.filter(([, label]) => label.toLocaleLowerCase('vi').includes(search.toLocaleLowerCase('vi')))
  return <div className={`admin-panel zenith min-h-screen bg-[#fafafa] text-zinc-900 ${collapsed ? 'sidebar-collapsed' : ''}`}>
    {mobileOpen && <button aria-label="Đóng menu" onClick={() => setMobileOpen(false)} className="fixed inset-0 z-40 bg-black/40 lg:hidden" />}
    <aside className={`admin-sidebar fixed inset-y-0 left-0 z-50 flex w-64 flex-col bg-[#18181b] text-zinc-400 transition-[width,transform] duration-200 ${mobileOpen ? 'translate-x-0' : '-translate-x-full lg:translate-x-0'}`}>
      <div className="flex h-[76px] shrink-0 items-center gap-3 px-6">
        <Link to="/admin" aria-label="ElectroShop quản trị" className="flex items-center gap-2.5 text-lg font-semibold tracking-tight text-white"><span className="flex h-8 w-8 items-center justify-center rounded-lg bg-white text-zinc-950"><Zap size={19} fill="currentColor" /></span><span className="sidebar-label">ElectroShop<span className="ml-1 text-zinc-500">.</span></span></Link>
        <button className="ml-auto lg:hidden" aria-label="Đóng menu" onClick={() => setMobileOpen(false)}><X size={18} /></button>
      </div>
      <div className="mx-4 mb-7 rounded-lg border border-white/10 bg-white/[.035] p-3 sidebar-label"><div className="flex items-center gap-2.5"><span className="flex h-8 w-8 items-center justify-center rounded-md border border-white/10 bg-white/5"><Store size={16} className="text-zinc-200" /></span><div className="min-w-0 flex-1"><p className="text-sm font-medium text-zinc-100">ElectroShop</p><p className="mt-0.5 text-xs text-zinc-500">Không gian quản trị</p></div><ChevronDown size={14} /></div></div>
      <nav aria-label="Quản trị" className="flex-1 space-y-5 overflow-y-auto px-3">
        {([['overview', 'TỔNG QUAN'], ['management', 'QUẢN LÝ CỬA HÀNG'], ['reports', 'THỐNG KÊ']] as const).map(([group, title]) => <div key={group}>
          <p className="sidebar-label mb-2 px-3 text-[11px] font-medium tracking-wider text-zinc-500">{title}</p>
          <div className="space-y-1">{navigation.filter(item => item[3] === group).map(([href, label, Icon]) => <Link key={href} to={href} title={collapsed ? label : undefined} aria-current={pathname === href ? 'page' : undefined} className={`flex h-11 items-center gap-3 rounded-md px-3 text-sm font-medium transition-colors ${pathname === href ? 'bg-white/10 text-white' : 'text-zinc-400 hover:bg-white/5 hover:text-zinc-100'}`}><Icon size={18} strokeWidth={1.6} /><span className="sidebar-label">{label}</span>{pathname === href && <span className="sidebar-label ml-auto h-1.5 w-1.5 rounded-full bg-white" />}</Link>)}</div>
        </div>)}
      </nav>
      <div className="mx-4 my-5 rounded-lg border border-white/10 p-3.5 sidebar-label"><p className="mb-1.5 text-sm font-medium text-zinc-200">Cửa hàng của bạn</p><p className="text-xs leading-5 text-zinc-500">Xem sản phẩm và trải nghiệm giao diện khách hàng.</p><Link to="/" className="mt-3 flex items-center justify-center rounded-md bg-white py-2 text-xs font-semibold text-zinc-900 hover:bg-zinc-200">Xem cửa hàng</Link></div>
      <div className="flex shrink-0 items-center gap-3 border-t border-white/10 px-5 py-4"><span className="flex h-9 w-9 shrink-0 items-center justify-center rounded-full bg-zinc-700 text-xs font-semibold text-white">{initials}</span><div className="sidebar-label min-w-0 flex-1"><p className="truncate text-sm font-medium text-zinc-200">{user.fullName}</p><p className="mt-0.5 text-xs text-zinc-500">Quản trị viên</p></div><button className="sidebar-label rounded p-1 hover:text-white" onClick={logout} title="Đăng xuất" aria-label="Đăng xuất"><LogOut size={17} /></button></div>
    </aside>
    <div className="admin-content transition-[padding] duration-200 lg:pl-64">
      <header className="sticky top-0 z-30 flex h-[76px] items-center gap-4 border-b border-zinc-200/80 bg-white/95 px-5 backdrop-blur sm:px-8">
        <button className="icon-btn lg:hidden" aria-label="Mở menu" onClick={() => setMobileOpen(true)}><Menu size={19} /></button>
        <button className="icon-btn hidden lg:flex" aria-label={collapsed ? 'Mở rộng thanh bên' : 'Thu gọn thanh bên'} onClick={() => setCollapsed(!collapsed)}>{collapsed ? <PanelLeftOpen size={18} /> : <PanelLeftClose size={18} />}</button>
        <span className="hidden h-5 w-px bg-zinc-200 sm:block" /><div className="flex items-center gap-2 text-sm"><span className="hidden text-zinc-400 sm:inline">Quản trị</span><span className="hidden text-zinc-300 sm:inline">/</span><span className="font-medium text-zinc-700">{current}</span></div>
        <div className="relative ml-auto"><button className="flex h-9 items-center gap-2 rounded-md border border-zinc-200 bg-white px-3 text-sm text-zinc-400 hover:bg-zinc-50" onClick={() => setSearchOpen(!searchOpen)} aria-expanded={searchOpen}><Search size={15} /><span className="hidden sm:inline">Đi đến trang...</span></button>
          {searchOpen && <div className="absolute right-0 top-12 w-64 rounded-xl border border-zinc-200 bg-white p-2 shadow-xl"><input autoFocus className="control mb-2" aria-label="Tìm trang quản trị" placeholder="Tìm chức năng..." value={search} onChange={e => setSearch(e.target.value)} />{searchResults.map(([href, label, Icon]) => <Link key={href} to={href} onClick={() => setSearchOpen(false)} className="flex items-center gap-3 rounded-md p-2.5 text-sm hover:bg-zinc-100"><Icon size={16} />{label}</Link>)}{!searchResults.length && <p className="p-3 text-sm text-zinc-500">Không tìm thấy.</p>}</div>}
        </div>
        <span className="hidden rounded-md border border-zinc-200 px-2 py-1 text-xs text-zinc-500 md:inline">Quản trị viên</span><span className="flex h-8 w-8 items-center justify-center rounded-full bg-zinc-900 text-[11px] font-medium text-white">{initials}</span>
      </header>
      <main className="mx-auto max-w-[1600px] p-5 sm:p-8"><Outlet /></main>
      <footer className="mx-5 flex flex-wrap justify-between gap-2 border-t border-zinc-200/70 py-5 text-xs text-zinc-400 sm:mx-8"><span>© {new Date().getFullYear()} ElectroShop</span><span>Hệ thống quản lý cửa hàng điện tử</span></footer>
    </div>
  </div>
}
