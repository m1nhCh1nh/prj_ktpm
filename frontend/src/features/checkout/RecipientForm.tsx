'use client'

import { MapPin } from 'lucide-react'
import type { Recipient } from './types'

export type RecipientErrors = Partial<Record<keyof Recipient, string>>

export function normalizePhone(value: string) {
  const compact = value.replace(/[\s.-]/g, '')
  if (compact.startsWith('+84')) return `0${compact.slice(3)}`
  return /^84\d{9}$/.test(compact) ? `0${compact.slice(2)}` : compact
}

export function validateRecipient(r: Recipient): RecipientErrors {
  const errors: RecipientErrors = {}
  if (r.fullName.trim().length < 2) errors.fullName = 'Vui lòng nhập họ tên người nhận.'
  if (!/^0\d{9}$/.test(normalizePhone(r.phone))) errors.phone = 'Số điện thoại gồm 10 số, bắt đầu bằng 0.'
  if (r.province.trim().length < 2) errors.province = 'Nhập Tỉnh/Thành phố.'
  if (r.district.trim().length < 2) errors.district = 'Nhập Quận/Huyện.'
  if (r.ward.trim().length < 2) errors.ward = 'Nhập Phường/Xã.'
  if (r.addressLine.trim().length < 5) errors.addressLine = 'Nhập số nhà, tên đường (tối thiểu 5 ký tự).'
  return errors
}

export function RecipientForm({ value, errors, onChange }: {
  value: Recipient; errors: RecipientErrors; onChange: (next: Recipient) => void
}) {
  const set = (key: keyof Recipient) => (text: string) => onChange({ ...value, [key]: key === 'note' ? text || null : text })
  return <fieldset id="recipient-form" className="rounded-2xl border border-slate-200 bg-white p-5">
    <legend className="sr-only">Thông tin giao hàng</legend>
    <h2 className="mb-4 flex items-center gap-2 font-bold text-slate-900"><MapPin size={18} />Thông tin giao hàng</h2>
    <div className="grid gap-4 sm:grid-cols-2">
      <Input label="Họ và tên" value={value.fullName} error={errors.fullName} onChange={set('fullName')} autoComplete="name" maxLength={100} />
      <Input label="Số điện thoại" value={value.phone} error={errors.phone} onChange={set('phone')} autoComplete="tel" inputMode="tel" maxLength={20} />
      <Input label="Tỉnh / Thành phố" value={value.province} error={errors.province} onChange={set('province')} autoComplete="address-level1" maxLength={100} />
      <Input label="Quận / Huyện" value={value.district} error={errors.district} onChange={set('district')} autoComplete="address-level2" maxLength={100} />
      <Input label="Phường / Xã" value={value.ward} error={errors.ward} onChange={set('ward')} autoComplete="address-level3" maxLength={100} />
      <Input label="Số nhà, tên đường" value={value.addressLine} error={errors.addressLine} onChange={set('addressLine')} autoComplete="address-line1" maxLength={200} />
    </div>
    <label className="mt-4 block text-sm font-medium text-slate-700">Ghi chú cho người giao (tuỳ chọn)
      <textarea value={value.note ?? ''} onChange={e => set('note')(e.target.value)} maxLength={300} rows={2} placeholder="Ví dụ: giao giờ hành chính, gọi trước khi đến"
        className="mt-1.5 w-full resize-none rounded-lg border border-slate-200 px-3 py-2.5 text-sm font-normal outline-none focus:border-blue-400 focus:ring-2 focus:ring-blue-50" />
    </label>
  </fieldset>
}

function Input({ label, value, error, onChange, ...attributes }: {
  label: string; value: string; error?: string; onChange: (value: string) => void
  autoComplete?: string; inputMode?: 'tel'; maxLength?: number
}) {
  return <label className="block text-sm font-medium text-slate-700">{label}
    <input {...attributes} value={value} onChange={e => onChange(e.target.value)} aria-invalid={!!error}
      className={`mt-1.5 w-full rounded-lg border px-3 py-2.5 text-sm font-normal outline-none focus:ring-2 ${error ? 'border-red-300 focus:border-red-400 focus:ring-red-50' : 'border-slate-200 focus:border-blue-400 focus:ring-blue-50'}`} />
    {error && <span role="alert" className="mt-1 block text-xs font-normal text-red-600">{error}</span>}
  </label>
}
