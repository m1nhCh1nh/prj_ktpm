'use client'

import { useId, useState } from 'react'
import { money, statuses } from './types'

type Activity = { date: string; revenue: number; orders: number }
export function Sparkline({ values, color }: { values: number[]; color: string }) {
  const id = useId().replaceAll(':', '')
  const data = values.length ? values : [0, 0]
  const low = Math.min(...data), high = Math.max(...data)
  const coordinates = data.map((v, i) => [i * 300 / Math.max(1, data.length - 1), high === low ? 24 : 42 - (v - low) / (high - low) * 34])
  const path = coordinates.map(([x, y], i) => i === 0 ? `M${x},${y}` : `C${(coordinates[i - 1][0] + x) / 2},${coordinates[i - 1][1]} ${(coordinates[i - 1][0] + x) / 2},${y} ${x},${y}`).join(' ')
  return <svg viewBox="0 0 300 50" preserveAspectRatio="none" className="h-12 w-full" aria-hidden="true"><defs><linearGradient id={id} x1="0" y1="0" x2="0" y2="1"><stop stopColor={color} stopOpacity=".14" /><stop offset="1" stopColor={color} stopOpacity=".015" /></linearGradient></defs><path d={`${path} L300,50 L0,50 Z`} fill={`url(#${id})`} /><path d={path} fill="none" stroke={color} strokeWidth="1.5" /></svg>
}

export function RevenueChart({ activity, from, to }: { activity: Activity[]; from: string; to: string }) {
  const [metric, setMetric] = useState<'revenue' | 'orders'>('revenue'); const [hover, setHover] = useState<number | null>(null)
  const gradientId = useId().replaceAll(':', '')
  const color = metric === 'revenue' ? '#ff4d00' : '#0c5269'
  const days = Math.max(1, Math.min(367, Math.round((Date.parse(to) - Date.parse(from)) / 86400000) + 1))
  const daily = new Map(activity.map(a => [a.date.slice(0, 10), a]))
  const points = Array.from({ length: days }, (_, i) => {
    const date = new Date(Date.parse(from) + i * 86400000).toISOString().slice(0, 10)
    return { date, value: daily.get(date)?.[metric] ?? 0 }
  })
  const max = Math.max(1, ...points.map(p => p.value)); const top = Math.ceil(max / (metric === 'revenue' ? 1000000 : 1)) * (metric === 'revenue' ? 1000000 : 1)
  const x = (index: number) => 55 + index * 695 / Math.max(1, days - 1); const y = (value: number) => 225 - value * 190 / top
  const path = points.map((p, i) => `${i === 0 ? 'M' : 'L'}${x(i)},${y(p.value)}`).join(' ')
  const formatAxis = (value: number) => metric === 'revenue' ? value >= 1000000 ? `${value / 1000000}tr` : `${value / 1000}k` : String(Math.round(value))
  return <section className="panel min-w-0"><div className="mb-6 flex flex-wrap items-start justify-between gap-3"><div><h2>Hiệu suất bán hàng</h2><p className="mt-1 text-sm text-zinc-400">Tổng hợp hoạt động theo ngày</p></div><div className="inline-flex rounded-lg bg-zinc-100 p-1 text-sm"><button className={`rounded-md px-3 py-1.5 ${metric === 'revenue' ? 'bg-white font-medium text-zinc-900 shadow-xs' : 'text-zinc-500'}`} onClick={() => { setMetric('revenue'); setHover(null) }}>Doanh thu</button><button className={`rounded-md px-3 py-1.5 ${metric === 'orders' ? 'bg-white font-medium text-zinc-900 shadow-xs' : 'text-zinc-500'}`} onClick={() => { setMetric('orders'); setHover(null) }}>Đơn hàng</button></div></div>
    <div className="relative"><div className="mb-1 h-6 text-sm text-zinc-500">{hover !== null && points[hover] ? <span>{points[hover].date.split('-').reverse().join('/')} · <strong className="font-medium text-zinc-900">{metric === 'revenue' ? money(points[hover].value) : points[hover].value + ' đơn hàng'}</strong></span> : <span className="text-xs">{metric === 'revenue' ? 'Doanh thu đơn đã giao (VND)' : 'Số lượng đơn được tạo'}</span>}</div>
      <svg viewBox="0 0 770 270" className="w-full" role="img" aria-label={metric === 'revenue' ? 'Biểu đồ doanh thu theo ngày' : 'Biểu đồ số lượng đơn hàng theo ngày'}>
        <defs><linearGradient id={gradientId} x1="0" y1="0" x2="0" y2="1"><stop offset="0%" stopColor={color} stopOpacity=".18" /><stop offset="100%" stopColor={color} stopOpacity=".015" /></linearGradient></defs>
        {[0, 1, 2, 3, 4].map(i => <g key={i}><line x1="55" x2="750" y1={y(top * i / 4)} y2={y(top * i / 4)} stroke="#f0f0f1" strokeDasharray="4 4" /><text x="43" y={y(top * i / 4) + 4} textAnchor="end" fontSize="12" fill="#a1a1aa">{formatAxis(top * i / 4)}</text></g>)}
        <path d={`${path} L${x(days - 1)},225 L55,225 Z`} fill={`url(#${gradientId})`} /><path d={path} fill="none" stroke={color} strokeWidth="2.5" strokeLinejoin="round" />
        {points.filter((_, i) => i === 0 || i === days - 1 || (days > 6 && i % Math.ceil(days / 5) === 0)).map(point => <text key={point.date} x={x(points.indexOf(point))} y="254" textAnchor="middle" fontSize="12" fill="#a1a1aa">{point.date.slice(8)}/{point.date.slice(5, 7)}</text>)}
        {points.map((point, i) => <rect key={point.date} x={x(i) - Math.max(3, 695 / days / 2)} y="30" width={Math.max(6, 695 / days)} height="200" fill="transparent" onMouseEnter={() => setHover(i)} onMouseLeave={() => setHover(null)}><title>{point.date}: {metric === 'revenue' ? money(point.value) : point.value + ' đơn'}</title></rect>)}
        {hover !== null && points[hover] && <g pointerEvents="none"><line x1={x(hover)} x2={x(hover)} y1="30" y2="225" stroke="#a1a1aa" strokeDasharray="4 4" /><circle cx={x(hover)} cy={y(points[hover].value)} r="4" fill="#18181b" stroke="white" strokeWidth="2" /></g>}
      </svg>
    </div>
    <div className="mt-1 flex items-center justify-center gap-2 text-xs text-zinc-500"><span className="h-2 w-2 rounded-full" style={{ background: color }} />{metric === 'revenue' ? 'Doanh thu thực nhận từ đơn đã giao' : 'Số đơn đặt trong ngày'}</div>
  </section>
}

const chartColors: Record<string, string> = { Delivered: '#ff4d00', Shipping: '#009f96', Confirmed: '#0c5269', Pending: '#ff9c00', Cancelled: '#ef4444' }
export function OrderDistribution({ counts }: { counts: { status: string; count: number }[] }) {
  const total = counts.reduce((sum, c) => sum + c.count, 0)
  let cumulative = 0
  const segments = counts.map(item => { const start = cumulative; cumulative += total ? item.count / total * 100 : 0; return `${chartColors[item.status] ?? '#d4d4d8'} ${start}% ${cumulative}%` })
  return <section className="panel"><h2>Trạng thái đơn hàng</h2><p className="mt-1 text-sm text-zinc-400">Phân bổ đơn hàng trong kỳ</p>
    <div className="relative mx-auto my-7 flex h-40 w-40 items-center justify-center rounded-full" style={{ background: total ? `conic-gradient(${segments.join(',')})` : '#f4f4f5' }} role="img" aria-label={counts.map(c => `${statuses[c.status]}: ${c.count}`).join(', ')}><div className="flex h-[116px] w-[116px] flex-col items-center justify-center rounded-full bg-white"><span className="text-3xl font-semibold tracking-tight">{total}</span><span className="mt-1 text-xs text-zinc-400">Đơn hàng</span></div></div>
    <div className="space-y-3">{Object.entries(statuses).map(([status, label]) => <div className="flex items-center gap-2.5 text-sm" key={status}><span className="h-2.5 w-2.5 rounded-full border border-black/5" style={{ background: chartColors[status] }} /><span className="text-zinc-500">{label}</span><span className="ml-auto font-medium tabular-nums">{counts.find(c => c.status === status)?.count ?? 0}</span></div>)}</div>
  </section>
}
