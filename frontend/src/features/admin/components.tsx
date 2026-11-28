'use client'

import { statuses } from './types'
import { Info } from 'lucide-react'

export function Status({ value }: { value: string }) {
  const color = value === 'Delivered' ? 'bg-green-50 text-green-700' : value === 'Cancelled' ? 'bg-red-50 text-red-700' : value === 'Pending' ? 'bg-amber-50 text-amber-800' : 'bg-blue-50 text-blue-700'
  return <span className={`inline-flex items-center gap-1.5 whitespace-nowrap rounded-full border border-current/10 px-2.5 py-1 text-xs font-medium ${color}`}><span className="h-1.5 w-1.5 rounded-full bg-current" />{statuses[value] ?? value}</span>
}
export function Notice({ error, success }: { error?: string; success?: string }) {
  return <>{error && <p role="alert" className="mb-4 rounded border border-red-200 bg-red-50 p-3 text-red-800">{error}</p>}{success && <p role="status" className="mb-4 rounded border border-green-200 bg-green-50 p-3 text-green-800">{success}</p>}</>
}
export function DemoNotice() {
  return <p className="mb-6 flex items-start gap-2 rounded-lg border border-zinc-200 bg-zinc-100/60 px-4 py-3 text-xs leading-5 text-zinc-500"><Info size={15} className="mt-0.5 shrink-0" /><span><strong className="font-medium text-zinc-600">Dữ liệu minh họa.</strong> Đơn hàng và doanh thu dùng để trải nghiệm quản trị; chuyển trạng thái mẫu không cập nhật tồn kho.</span></p>
}
export function Pagination({ page, total, pageSize = 10, onChange }: { page: number; total: number; pageSize?: number; onChange: (page: number) => void }) {
  const pages = Math.max(1, Math.ceil(total / pageSize))
  return <div className="mt-4 flex flex-wrap items-center justify-between gap-3 text-sm text-slate-600">
    <span>{total} kết quả · Trang {page}/{pages}</span>
    <div className="flex gap-2"><button className="btn" disabled={page <= 1} onClick={() => onChange(page - 1)}>Trước</button><button className="btn" disabled={page >= pages} onClick={() => onChange(page + 1)}>Sau</button></div>
  </div>
}
export function PeriodFields({ from, to, setFrom, setTo }: { from: string; to: string; setFrom: (v: string) => void; setTo: (v: string) => void }) {
  return <><label className="field">Từ ngày<input type="date" value={from} max={to} onChange={e => setFrom(e.target.value)} required /></label>
    <label className="field">Đến ngày<input type="date" value={to} min={from} onChange={e => setTo(e.target.value)} required /></label></>
}
export function defaultPeriod() {
  const end = new Date(); const start = new Date(); start.setDate(end.getDate() - 29)
  const iso = (date: Date) => `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`
  return { from: iso(start), to: iso(end) }
}
