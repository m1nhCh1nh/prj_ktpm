'use client'

import { BadgePercent, X } from 'lucide-react'
import Link from 'next/link'
import { useState, type FormEvent } from 'react'
import { setVoucherCode } from './cartStore'
import { formatVnd } from './format'
import type { VoucherQuote } from './types'

export function VoucherBox({ code, result, loading, authenticated, next }: {
  code: string; result: VoucherQuote | null; loading: boolean; authenticated: boolean; next: string
}) {
  const [draft, setDraft] = useState('')

  function apply(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (draft.trim()) { setVoucherCode(draft); setDraft('') }
  }

  if (!authenticated)
    return <p className="rounded-lg bg-slate-50 p-3 text-sm text-slate-500"><BadgePercent size={16} className="mr-1.5 inline" />
      <Link href={`/login?next=${encodeURIComponent(next)}`} className="font-semibold text-blue-700 hover:underline">Đăng nhập</Link> để nhập mã giảm giá.</p>

  return <div>
    <label htmlFor="voucher-code" className="mb-2 block text-sm font-semibold text-slate-800">Mã giảm giá</label>
    {code ? <div className={`flex items-start justify-between gap-3 rounded-lg border p-3 text-sm ${result && !result.applied && !loading ? 'border-red-200 bg-red-50 text-red-700' : 'border-emerald-200 bg-emerald-50 text-emerald-800'}`}>
      <div role="status">
        <p className="font-bold tracking-wide">{code}</p>
        <p className="mt-0.5">{loading && !result ? 'Đang kiểm tra...' : result?.applied ? `Đã áp dụng, giảm ${formatVnd(result.discountAmount)}` : result?.message ?? 'Đang kiểm tra...'}</p>
      </div>
      <button type="button" onClick={() => setVoucherCode('')} aria-label="Bỏ mã giảm giá" className="rounded p-1 hover:bg-black/5"><X size={16} /></button>
    </div> : <form onSubmit={apply} className="flex gap-2">
      <input id="voucher-code" value={draft} onChange={e => setDraft(e.target.value)} maxLength={50} placeholder="Nhập mã (ví dụ WELCOME10)" autoComplete="off"
        className="min-w-0 flex-1 rounded-lg border border-slate-200 bg-white px-3 py-2.5 text-sm uppercase outline-none placeholder:normal-case focus:border-blue-400 focus:ring-2 focus:ring-blue-50" />
      <button disabled={!draft.trim()} className="rounded-lg bg-slate-900 px-4 text-sm font-semibold text-white hover:bg-slate-700 disabled:opacity-40">Áp dụng</button>
    </form>}
  </div>
}
