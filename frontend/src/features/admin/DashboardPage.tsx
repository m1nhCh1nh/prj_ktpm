'use client'

import { useEffect, useState } from 'react'
import Link from 'next/link'
import { Wallet, ShoppingBag, Clock3, Package, CalendarDays, Download, ReceiptText, CircleCheck, CircleDot, Boxes } from 'lucide-react'
import { useAuth } from '@/shared/useAuth'
import { read, errorMessage } from './adminApi'
import { DemoNotice, Notice, PeriodFields, Status, defaultPeriod } from './components'
import { money, dateTime, statuses, type Dashboard } from './types'
import { RevenueChart, OrderDistribution, Sparkline } from './charts'

export function DashboardPage() {
  const { user } = useAuth()
  const [data, setData] = useState<Dashboard | null>(null); const [error, setError] = useState('')
  const [period, setPeriod] = useState(defaultPeriod); const [applied, setApplied] = useState(defaultPeriod)
  const [loading, setLoading] = useState(true); const [showPeriod, setShowPeriod] = useState(false)
  useEffect(() => {
    const controller = new AbortController(); setLoading(true); setError('')
    read<Dashboard>(`dashboard?from=${applied.from}&to=${applied.to}`, controller.signal)
      .then(setData).catch(e => { if (!controller.signal.aborted) setError(errorMessage(e)) })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [applied])
  const shortDate = (value: string) => value.split('-').reverse().join('/')
  const metrics = data ? [
    { label: 'Tổng doanh thu', value: money(data.revenue), note: 'Từ các đơn hàng đã giao', icon: Wallet, link: '/admin/reports', color: '#ff4d00', tint: '#fff0e8', values: (data.dailyActivity ?? []).map(d => d.revenue) },
    { label: 'Tổng đơn hàng', value: data.orderCount.toLocaleString('vi-VN'), note: 'Đơn hàng trong khoảng thời gian', icon: ShoppingBag, link: '/admin/orders', color: '#0c5269', tint: '#eaf2f5', values: (data.dailyActivity ?? []).map(d => d.orders) },
    { label: 'Đang chờ duyệt', value: data.pendingOrders.toLocaleString('vi-VN'), note: 'Đơn hàng cần được xử lý', icon: Clock3, link: '/admin/orders', color: '#009f96', tint: '#e7f7f5', values: (data.dailyActivity ?? []).map(d => d.pending ?? 0) },
    { label: 'Sản phẩm đang bán', value: data.productCount.toLocaleString('vi-VN'), note: `${(data.productCategories ?? []).length} danh mục có sản phẩm đang bán`, icon: Package, link: '/admin/products', color: '#f4a000', tint: '#fff8e7', values: (data.productCategories ?? []).map(d => d.count) },
  ] : []
  const activity = data?.recentOrders.flatMap(order => order.history.map(entry => ({ ...entry, order }))).sort((a, b) => b.changedAt.localeCompare(a.changedAt)).slice(0, 4) ?? []
  return <>
    <div className="mb-7 flex flex-wrap items-center justify-between gap-4"><div><h1>Tổng quan cửa hàng</h1><p className="text-sm text-zinc-500">Chào {user?.fullName}. Cùng xem hoạt động của ElectroShop hôm nay.</p></div>
      <div className="flex flex-wrap gap-2"><button className="btn" onClick={() => setShowPeriod(!showPeriod)} aria-expanded={showPeriod}><CalendarDays size={15} />{shortDate(applied.from)} – {shortDate(applied.to)}</button><Link href="/admin/reports" className="btn btn-primary"><Download size={15} />Xuất báo cáo</Link></div>
    </div>
    {showPeriod && <form className="panel mb-5 flex flex-wrap items-end gap-3" onSubmit={e => { e.preventDefault(); setApplied({ ...period }); setShowPeriod(false) }}><PeriodFields {...period} setFrom={from => setPeriod({ ...period, from })} setTo={to => setPeriod({ ...period, to })} /><button className="btn btn-primary">Áp dụng</button></form>}
    <Notice error={error} />{data?.isDemo && <DemoNotice />}
    {loading ? <div role="status" className="grid animate-pulse gap-5 sm:grid-cols-2 xl:grid-cols-4">{[1, 2, 3, 4].map(i => <div key={i} className="panel h-36 bg-zinc-100" />)}<p className="text-sm text-zinc-500">Đang tải tổng quan...</p></div> : data && <>
      <div className="mb-6 grid gap-5 sm:grid-cols-2 xl:grid-cols-4">{metrics.map(({ label, value, note, icon: Icon, link, color, tint, values }) => <Link href={link} className="metric-card group overflow-hidden" key={label}><div className="flex items-center justify-between"><p className="text-sm font-medium text-zinc-500">{label}</p><span className="flex h-10 w-10 items-center justify-center rounded-xl" style={{ color, background: tint }}><Icon size={20} strokeWidth={1.7} /></span></div><p className="mt-3 text-[1.65rem] leading-none font-semibold tracking-tight text-zinc-950">{value}</p><p className="mt-3 text-xs text-zinc-500">{note}</p><div className="metric-chart"><Sparkline values={values} color={color} /></div></Link>)}</div>
      <div className="mb-6 grid gap-6 xl:grid-cols-[minmax(0,1.9fr)_minmax(300px,1fr)]">
        <RevenueChart activity={data.dailyActivity ?? []} from={applied.from} to={applied.to} />
        <OrderDistribution counts={data.statusCounts ?? []} />
      </div>
      <div className="grid items-start gap-6 xl:grid-cols-[minmax(0,1.9fr)_minmax(300px,1fr)]">
        <section className="panel p-0! overflow-hidden"><div className="card-heading"><div><h2>Đơn hàng gần đây</h2><p>Các giao dịch mới nhất từ cửa hàng</p></div><Link href="/admin/orders" className="btn btn-small">Xem tất cả</Link></div>
          <div className="table-wrap"><table><thead><tr><th>Khách hàng</th><th>Mã đơn</th><th>Trạng thái</th><th className="text-right!">Tổng tiền</th></tr></thead><tbody>{data.recentOrders.map(order => <tr key={order.id}><td><div className="flex items-center gap-3"><span className="avatar">{order.customerName.split(' ').map(w => w[0]).slice(-2).join('')}</span><div><p className="whitespace-nowrap font-medium text-zinc-800">{order.customerName}</p><p className="mt-1 text-xs text-zinc-400">{order.email}</p></div></div></td><td><Link href={`/admin/orders?order=${order.id}`} className="whitespace-nowrap text-zinc-500 hover:underline">{order.orderCode}</Link></td><td><Status value={order.status} /></td><td className="whitespace-nowrap text-right font-medium tabular-nums">{money(order.finalTotal)}</td></tr>)}{!data.recentOrders.length && <tr><td colSpan={4} className="py-10 text-center text-zinc-400">Chưa có đơn hàng.</td></tr>}</tbody></table></div>
          <div className="flex items-center gap-2 px-6 py-4 text-xs text-zinc-400"><ReceiptText size={14} />Hiển thị {data.recentOrders.length} đơn hàng gần nhất</div>
        </section>
        <div className="space-y-6"><section className="panel"><div className="mb-6"><h2>Hoạt động gần đây</h2><p className="mt-1 text-sm text-zinc-400">Lịch sử cập nhật đơn hàng</p></div><div className="space-y-5">{activity.map((entry, i) => <Link href={`/admin/orders?order=${entry.order.id}`} key={i} className="flex gap-3"><span className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full bg-zinc-100 text-zinc-600">{entry.status === 'Delivered' ? <CircleCheck size={15} /> : <CircleDot size={15} />}</span><div><p className="text-sm font-medium text-zinc-700">{statuses[entry.status] ?? entry.status}</p><p className="mt-1 text-xs leading-5 text-zinc-400">{entry.order.orderCode} · {entry.order.customerName}</p><p className="mt-1 text-xs text-zinc-400">{dateTime(entry.changedAt)}</p></div></Link>)}{!activity.length && <p className="text-sm text-zinc-400">Chưa có hoạt động.</p>}</div></section>
          <section className="panel"><div className="flex gap-3"><span className="flex h-10 w-10 items-center justify-center rounded-lg bg-zinc-100"><Boxes size={20} strokeWidth={1.5} /></span><div><h2>Kiểm tra tồn kho</h2><p className="mt-1 text-sm leading-6 text-zinc-500">{data.lowStockProducts} sản phẩm có số lượng còn lại từ 5 trở xuống.</p></div></div><Link href="/admin/products" className="btn mt-4 w-full">Quản lý sản phẩm</Link></section>
        </div>
      </div>
    </>}
  </>
}
