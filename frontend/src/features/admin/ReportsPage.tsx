'use client'

import { useState } from 'react'
import { FileSpreadsheet, FileText, Download, CalendarDays, Info, Check } from 'lucide-react'
import { downloadReport, errorMessage } from './adminApi'
import { Notice, PeriodFields, defaultPeriod } from './components'

export function ReportsPage() {
  const [period, setPeriod] = useState(defaultPeriod); const [busy, setBusy] = useState('')
  const [error, setError] = useState(''); const [success, setSuccess] = useState('')
  async function download(format: 'excel' | 'pdf') {
    if (!period.from || !period.to || period.from > period.to) { setError('Chọn khoảng ngày hợp lệ.'); return }
    setBusy(format); setError(''); setSuccess('')
    try { await downloadReport(format, period.from, period.to); setSuccess('Đã tải báo cáo ' + (format === 'excel' ? 'Excel.' : 'PDF.')) }
    catch (e) { setError(errorMessage(e)) } finally { setBusy('') }
  }
  return <><h1>Báo cáo</h1><p className="subtitle">Tổng hợp đơn hàng và xuất dữ liệu để theo dõi hoạt động kinh doanh.</p>
    <Notice error={error} success={success} />
    <div className="max-w-5xl"><section className="panel mb-6"><div className="mb-6 flex items-start gap-3"><span className="flex h-10 w-10 items-center justify-center rounded-lg border border-zinc-200 bg-zinc-50"><CalendarDays size={19} strokeWidth={1.5} /></span><div><h2>Khoảng thời gian báo cáo</h2><p className="mt-1 text-sm text-zinc-400">Chọn khoảng thời gian xuất dữ liệu, tối đa 366 ngày.</p></div></div>
      <div className="grid max-w-xl gap-4 sm:grid-cols-2"><PeriodFields {...period} setFrom={from => setPeriod({ ...period, from })} setTo={to => setPeriod({ ...period, to })} /></div>
    </section><div className="grid gap-6 sm:grid-cols-2">{([
      ['excel', 'Báo cáo Excel', 'Bảng tính chi tiết để lọc, tổng hợp và phân tích dữ liệu đơn hàng.', 'XLSX', FileSpreadsheet],
      ['pdf', 'Báo cáo PDF', 'Báo cáo trình bày sẵn, phù hợp để lưu trữ, chia sẻ hoặc in ấn.', 'PDF', FileText],
    ] as const).map(([format, title, description, extension, Icon]) => <section className="panel" key={format}>
      <div className="mb-6 flex items-center justify-between"><span className="flex h-12 w-12 items-center justify-center rounded-xl border border-zinc-200 bg-zinc-50"><Icon size={24} strokeWidth={1.4} /></span><span className="rounded-md border border-zinc-200 px-2 py-1 font-mono text-xs text-zinc-500">{extension}</span></div>
      <h2>{title}</h2><p className="mt-2 min-h-12 text-sm leading-6 text-zinc-500">{description}</p>
      <div className="my-5 space-y-2 border-y border-zinc-100 py-4 text-sm text-zinc-500">{['Mã đơn, khách hàng và trạng thái', 'Giá trị đơn hàng và ngày đặt', 'Tổng doanh thu từ đơn đã giao'].map(item => <p key={item} className="flex items-center gap-2"><Check size={14} className="text-zinc-400" />{item}</p>)}</div>
      <button className={`btn w-full ${format === 'excel' ? 'btn-primary' : ''}`} disabled={!!busy} onClick={() => void download(format)}><Download size={16} />{busy === format ? 'Đang tạo báo cáo...' : `Tải ${extension}`}</button>
    </section>)}</div><p className="mt-6 flex items-start gap-2 text-xs leading-5 text-zinc-400"><Info size={14} className="mt-0.5 shrink-0" />Ngày giờ trong file dùng UTC. Báo cáo sẽ ghi rõ “DỮ LIỆU MẪU” khi đơn hàng ở chế độ demo.</p></div>
  </>
}
