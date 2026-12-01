'use client'

import { useEffect, useState } from 'react'
import { ShieldPlus } from 'lucide-react'
import type { Product } from '@/shared/types'
import { buildPcApi, formatVnd } from './buildPcApi'
import type { AddonOption, ProductPriceQuote, SelectedAddons } from './types'

/**
 * Widget tick chọn gói bảo hành / dịch vụ kèm theo (Decorator ở backend), nhúng vào trang chi tiết sản phẩm.
 * `onChange` trả { codes, surcharge, summary } để nút thêm vào giỏ (TV3) gửi kèm; giá cuối do server tính lại.
 */
export function AddonSelector({ product, onChange }: { product: Product; onChange?: (value: SelectedAddons | null) => void }) {
  const [options, setOptions] = useState<AddonOption[]>([])
  const [codes, setCodes] = useState<string[]>([])
  const [quote, setQuote] = useState<ProductPriceQuote | null>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    const controller = new AbortController()
    setOptions([]); setCodes([]); setQuote(null)
    buildPcApi.addons(product.id, controller.signal).then(setOptions).catch(() => { /* Ẩn widget nếu không tải được. */ })
    return () => controller.abort()
  }, [product.id])

  useEffect(() => {
    if (codes.length === 0) { setQuote(null); setError(''); onChange?.(null); return }
    const controller = new AbortController()
    buildPcApi.quote(product.id, codes, controller.signal).then(result => {
      setQuote(result); setError('')
      onChange?.({ codes, surcharge: result.addonSurcharge, summary: result.addonServicesSummary ?? '' })
    }).catch(() => { if (!controller.signal.aborted) setError('Không tính được giá dịch vụ, vui lòng thử lại.') })
    return () => controller.abort()
    // onChange do trang cha truyền vào; chỉ chạy lại khi lựa chọn đổi.
  }, [codes, product.id])

  if (options.length === 0) return null
  const estimate = product.basePrice + options.filter(o => codes.includes(o.code)).reduce((sum, o) => sum + o.price, 0)
  const toggle = (code: string) => setCodes(list => list.includes(code) ? list.filter(c => c !== code) : [...list, code])

  return <fieldset className="mt-6 rounded-xl border border-slate-200 p-4">
    <legend className="flex items-center gap-2 px-1 font-semibold text-slate-900"><ShieldPlus size={18} />Dịch vụ kèm theo</legend>
    <div className="space-y-2">
      {options.map(option => <label key={option.code} className={`flex cursor-pointer items-start gap-3 rounded-lg border p-3 transition ${codes.includes(option.code) ? 'border-blue-300 bg-blue-50/60' : 'border-slate-100 hover:border-slate-200'}`}>
        <input type="checkbox" className="mt-1" checked={codes.includes(option.code)} onChange={() => toggle(option.code)} />
        <span className="flex-1">
          <span className="flex flex-wrap justify-between gap-2 text-sm font-semibold text-slate-800"><span>{option.name}</span><span className="text-orange-600">+{formatVnd(option.price)}</span></span>
          <span className="mt-0.5 block text-xs leading-5 text-slate-500">{option.description}</span>
        </span>
      </label>)}
    </div>
    {codes.length > 0 && <div className="mt-3 flex items-baseline justify-between border-t border-slate-100 pt-3">
      <span className="text-sm text-slate-500">Giá kèm dịch vụ</span>
      <span className="text-xl font-bold text-orange-600" aria-live="polite">{formatVnd(quote?.unitPrice ?? estimate)}</span>
    </div>}
    {error && <p role="alert" className="mt-2 text-sm text-red-700">{error}</p>}
  </fieldset>
}
