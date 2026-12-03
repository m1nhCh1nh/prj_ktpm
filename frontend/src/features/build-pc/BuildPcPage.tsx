'use client'

import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import {
  Box, CircleCheck, CircleX, CircuitBoard, Cpu, Fan, HardDrive, Info, Loader2, MemoryStick, Monitor, RotateCcw,
  Save, Search, ShoppingCart, Sparkles, Trash2, TriangleAlert, Zap,
} from 'lucide-react'
import { ProductImage } from '@/shared/ProductImage'
import { useAuth } from '@/shared/useAuth'
import { addBatchToCart } from '@/features/checkout/cartStore'
import { buildPcApi, errorMessage, formatVnd } from './buildPcApi'
import { estimatedLoad, incompatibility, specChips, type Selected } from './compatibility'
import type { PcBuildPreview, PcBuildSelection, PcBuildSlot, PcPart, SavedPcBuild, SlotKey } from './types'

const STORAGE_KEY = 'electroshop:build-pc'
const ICONS: Record<SlotKey, typeof Cpu> = {
  cpu: Cpu, mainboard: CircuitBoard, ram: MemoryStick, vga: Monitor, psu: Zap, storage: HardDrive, case: Box, cooler: Fan,
}

const toSelection = (selected: Selected): PcBuildSelection =>
  Object.fromEntries(Object.entries(selected).map(([slot, part]) => [`${slot}Id`, part?.productId ?? null]))

export function BuildPcPage() {
  const { isAuthenticated } = useAuth()
  const [slots, setSlots] = useState<PcBuildSlot[]>([])
  const [parts, setParts] = useState<Partial<Record<SlotKey, PcPart[]>>>({})
  const [selected, setSelected] = useState<Selected>({})
  const [preview, setPreview] = useState<{ key: string; data: PcBuildPreview } | null>(null)
  const [checking, setChecking] = useState(false)
  const [previewFailed, setPreviewFailed] = useState(false)
  const [openSlot, setOpenSlot] = useState<SlotKey | null>(null)
  const [loadError, setLoadError] = useState('')
  const [notice, setNotice] = useState('')
  const [cartFeedback, setCartFeedback] = useState<{ key: string; ok: boolean; text: string } | null>(null)
  const restored = useRef(false)

  // Tải danh sách bước và linh kiện của mọi bước một lần.
  useEffect(() => {
    const controller = new AbortController()
    buildPcApi.slots(controller.signal).then(async list => {
      setSlots(list)
      const entries = await Promise.all(list.map(async s => [s.slot, await buildPcApi.parts(s.slot, controller.signal)] as const))
      setParts(Object.fromEntries(entries))
    }).catch(() => { if (!controller.signal.aborted) setLoadError('Không tải được danh sách linh kiện. Kiểm tra máy chủ API.') })
    return () => controller.abort()
  }, [])

  const byId = useMemo(() => {
    const map = new Map<number, PcPart>()
    Object.values(parts).flat().forEach(part => part && map.set(part.productId, part))
    return map
  }, [parts])

  const applySelection = useCallback((selection: PcBuildSelection) => {
    const next: Selected = {}
    for (const id of Object.values(selection)) {
      const part = typeof id === 'number' ? byId.get(id) : undefined
      if (part) next[part.slot] = part
    }
    setSelected(next)
  }, [byId])

  // Khôi phục cấu hình đang dở (ví dụ sau khi đi đăng nhập) khi đã có dữ liệu linh kiện.
  useEffect(() => {
    if (restored.current || byId.size === 0) return
    restored.current = true
    try {
      const saved = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '{}') as PcBuildSelection
      if (saved && typeof saved === 'object') applySelection(saved)
    } catch { /* Bỏ qua dữ liệu cũ hỏng. */ }
  }, [byId, applySelection])

  const selection = useMemo(() => toSelection(selected), [selected])
  const selectionKey = JSON.stringify(selection)
  useEffect(() => { if (restored.current) localStorage.setItem(STORAGE_KEY, selectionKey) }, [selectionKey])

  // Tổng tiền hiện ngay ở client; kiểm tra tương thích chính thức do Builder ở server trả về (debounce).
  useEffect(() => {
    if (selectionKey === '{}') { setPreview(null); setChecking(false); return }
    const controller = new AbortController()
    setChecking(true); setPreviewFailed(false)
    const timer = window.setTimeout(() => {
      buildPcApi.preview(JSON.parse(selectionKey), controller.signal)
        .then(data => setPreview({ key: selectionKey, data }))
        .catch(() => { if (!controller.signal.aborted) setPreviewFailed(true) })
        .finally(() => { if (!controller.signal.aborted) setChecking(false) })
    }, 250)
    return () => { controller.abort(); window.clearTimeout(timer) }
  }, [selectionKey])

  const clientTotal = Object.values(selected).reduce((sum, part) => sum + (part?.price ?? 0), 0)
  const current = preview?.key === selectionKey ? preview.data : null
  const total = current?.totalPrice ?? clientTotal
  const load = current?.estimatedPower ?? estimatedLoad(selected)
  const hasOutOfStockPart = current?.components.some(part => part.stockQuantity <= 0) ?? false

  const choose = (part: PcPart) => { setSelected(s => ({ ...s, [part.slot]: part })); setOpenSlot(null); setNotice('') }
  const remove = (slot: SlotKey) => setSelected(s => { const next = { ...s }; delete next[slot]; return next })
  const addBuildToCart = () => {
    if (!current || !current.isComplete || !current.isCompatible || hasOutOfStockPart) return
    const added = addBatchToCart(current.components.map(part => ({
      id: part.productId,
      name: part.name,
      imageUrl: part.imageUrl,
      basePrice: part.price,
      stockQuantity: part.stockQuantity,
    })))
    setCartFeedback({
      key: selectionKey,
      ok: added,
      text: added ? 'Đã thêm toàn bộ cấu hình vào giỏ hàng.' : 'Giỏ hàng đã đạt giới hạn, hãy bớt sản phẩm rồi thử lại.',
    })
  }

  const suggest = async (profile: 'office' | 'gaming') => {
    setNotice('')
    try { applySelection((await buildPcApi.suggest(profile)).selection); setOpenSlot(null) }
    catch (error) { setNotice(errorMessage(error, 'Không tạo được gợi ý cấu hình.')) }
  }

  if (loadError) return <p role="alert" className="mx-auto max-w-7xl px-4 py-16 text-center text-red-700">{loadError}</p>

  return <section className="mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-8">
    <div className="flex flex-wrap items-end justify-between gap-4">
      <div>
        <h1 className="text-3xl font-bold tracking-tight text-slate-900">Build PC</h1>
        <p className="mt-2 text-slate-500">Chọn lần lượt từng linh kiện, hệ thống tự kiểm tra tương thích và tính tổng tiền.</p>
      </div>
      <div className="flex flex-wrap gap-2">
        <button type="button" onClick={() => suggest('office')} className="inline-flex items-center gap-2 rounded-lg border border-slate-200 bg-white px-4 py-2.5 text-sm font-semibold text-slate-700 hover:border-blue-300 hover:text-blue-700"><Sparkles size={16} />Gợi ý văn phòng</button>
        <button type="button" onClick={() => suggest('gaming')} className="inline-flex items-center gap-2 rounded-lg border border-slate-200 bg-white px-4 py-2.5 text-sm font-semibold text-slate-700 hover:border-blue-300 hover:text-blue-700"><Sparkles size={16} />Gợi ý gaming</button>
        <button type="button" onClick={() => { setSelected({}); setOpenSlot(null) }} className="inline-flex items-center gap-2 rounded-lg px-4 py-2.5 text-sm font-semibold text-slate-500 hover:text-red-700"><RotateCcw size={16} />Làm lại</button>
      </div>
    </div>
    {notice && <p role="alert" className="mt-4 rounded-lg bg-red-50 px-4 py-3 text-sm text-red-700">{notice}</p>}

    <div className="mt-8 grid items-start gap-6 lg:grid-cols-[1fr_360px]">
      <ol className="space-y-3">
        {slots.length === 0 && <li className="rounded-2xl border border-slate-200 bg-white p-8 text-center text-slate-500"><Loader2 className="mx-auto mb-2 animate-spin" />Đang tải linh kiện...</li>}
        {slots.map(slot => {
          const part = selected[slot.slot]
          const Icon = ICONS[slot.slot]
          const issues = current?.issues.filter(i => i.slot === slot.slot) ?? []
          return <li key={slot.slot} className="rounded-2xl border border-slate-200 bg-white">
            <div className="flex flex-wrap items-center gap-4 p-4">
              <span className="flex h-11 w-11 shrink-0 items-center justify-center rounded-xl bg-blue-50 text-blue-700"><Icon size={20} /></span>
              <div className="min-w-0 flex-1">
                <p className="text-xs font-semibold uppercase tracking-wide text-slate-400">Bước {slot.step} · {slot.label}{slot.required ? ' · bắt buộc' : ' · tùy chọn'}</p>
                {part
                  ? <div className="mt-1 flex items-center gap-3">
                      <ProductImage src={part.imageUrl} alt="" className="h-12 w-12 shrink-0 rounded-lg border border-slate-100 object-contain p-1" />
                      <div className="min-w-0">
                        <Link to={`/products/${part.productId}`} className="line-clamp-2 font-semibold text-slate-800 hover:text-blue-700">{part.name}</Link>
                        <div className="mt-1 flex flex-wrap gap-1.5">{specChips(part).map(c => <span key={c} className="rounded bg-slate-100 px-2 py-0.5 text-xs text-slate-600">{c}</span>)}</div>
                      </div>
                    </div>
                  : <p className="mt-1 text-slate-400">Chưa chọn</p>}
              </div>
              {part && <p className="font-bold text-orange-600">{formatVnd(part.price)}</p>}
              <div className="flex gap-2">
                <button type="button" aria-expanded={openSlot === slot.slot} onClick={() => setOpenSlot(o => o === slot.slot ? null : slot.slot)}
                  className="rounded-lg bg-blue-700 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-800">{part ? 'Đổi' : 'Chọn'}</button>
                {part && <button type="button" onClick={() => remove(slot.slot)} aria-label={`Bỏ ${slot.label}`} className="rounded-lg border border-slate-200 px-3 py-2 text-slate-500 hover:text-red-700"><Trash2 size={16} /></button>}
              </div>
            </div>
            {issues.length > 0 && <ul className="space-y-1 border-t border-slate-100 px-4 py-3">{issues.map(i => <IssueLine key={i.message} severity={i.severity} message={i.message} />)}</ul>}
            {openSlot === slot.slot && <PartPicker parts={parts[slot.slot] ?? []} selected={selected} current={part} onChoose={choose} />}
          </li>
        })}
      </ol>

      <aside className="space-y-4 lg:sticky lg:top-6">
        <div className="rounded-2xl border border-slate-200 bg-white p-5">
          <p className="text-sm text-slate-500">Tổng tiền cấu hình</p>
          <p className="mt-1 text-3xl font-bold tracking-tight text-orange-600" aria-live="polite">{formatVnd(total)}</p>
          <p className="mt-1 text-xs text-slate-400">Giá linh kiện, chưa gồm VAT, giảm giá và phí vận chuyển.</p>
          <dl className="mt-4 space-y-2 border-t border-slate-100 pt-4 text-sm">
            <div className="flex justify-between"><dt className="text-slate-500">Số linh kiện</dt><dd className="font-semibold">{Object.keys(selected).length}</dd></div>
            <div className="flex justify-between"><dt className="text-slate-500">Công suất ước tính</dt><dd className="font-semibold">{load}W</dd></div>
            {current && <div className="flex justify-between"><dt className="text-slate-500">Nguồn khuyến nghị</dt><dd className="font-semibold">≥ {current.recommendedPsu}W</dd></div>}
          </dl>
          <div className="mt-4 rounded-xl bg-slate-50 p-3 text-sm">
            {Object.keys(selected).length === 0 ? <p className="flex items-center gap-2 text-slate-500"><Info size={16} />Bắt đầu từ CPU hoặc dùng cấu hình gợi ý.</p>
              : previewFailed ? <p className="flex items-center gap-2 text-red-700"><CircleX size={16} />Không kiểm tra được tương thích, thử lại sau.</p>
              : checking || !current ? <p className="flex items-center gap-2 text-slate-500"><Loader2 size={16} className="animate-spin" />Đang kiểm tra tương thích...</p>
              : !current.isCompatible ? <p className="flex items-center gap-2 font-semibold text-red-700"><CircleX size={16} />Có linh kiện không tương thích</p>
              : current.isComplete ? <p className="flex items-center gap-2 font-semibold text-emerald-700"><CircleCheck size={16} />Cấu hình tương thích, đủ linh kiện</p>
              : <p className="flex items-center gap-2 font-semibold text-amber-700"><TriangleAlert size={16} />Tương thích, còn thiếu linh kiện bắt buộc</p>}
          </div>
          {current && current.issues.some(i => !i.slot) && <ul className="mt-3 space-y-1">{current.issues.filter(i => !i.slot).map(i => <IssueLine key={i.message} severity={i.severity} message={i.message} />)}</ul>}
          {current?.isComplete && current.isCompatible && <div className="mt-4 border-t border-slate-100 pt-4">
            <button type="button" onClick={addBuildToCart} disabled={hasOutOfStockPart}
              className="inline-flex w-full items-center justify-center gap-2 rounded-xl bg-blue-700 px-5 py-3 text-sm font-bold text-white transition hover:bg-blue-800 disabled:cursor-not-allowed disabled:bg-slate-300">
              <ShoppingCart size={18} />{hasOutOfStockPart ? 'Có linh kiện tạm hết hàng' : 'Thêm cả bộ vào giỏ hàng'}
            </button>
            {hasOutOfStockPart && <p className="mt-2 text-xs text-amber-700">Hãy thay linh kiện hết hàng trước khi mua cấu hình.</p>}
            {cartFeedback?.key === selectionKey && <p role={cartFeedback.ok ? 'status' : 'alert'} className={`mt-2 text-sm ${cartFeedback.ok ? 'text-emerald-700' : 'text-red-700'}`}>{cartFeedback.text}</p>}
            {cartFeedback?.key === selectionKey && cartFeedback.ok && <Link to="/cart" className="mt-2 block text-center text-sm font-semibold text-blue-700 hover:underline">Xem giỏ hàng và thanh toán →</Link>}
          </div>}
        </div>
        <SavedBuilds isAuthenticated={isAuthenticated} canSave={!!current && current.isCompatible && current.components.length > 0}
          selection={selection} onLoad={applySelection} />
      </aside>
    </div>
  </section>
}

function IssueLine({ severity, message }: { severity: 'error' | 'warning'; message: string }) {
  return <li className={`flex items-start gap-2 text-sm ${severity === 'error' ? 'text-red-700' : 'text-amber-700'}`}>
    {severity === 'error' ? <CircleX size={16} className="mt-0.5 shrink-0" /> : <TriangleAlert size={16} className="mt-0.5 shrink-0" />}{message}
  </li>
}

function PartPicker({ parts, selected, current, onChoose }: { parts: PcPart[]; selected: Selected; current?: PcPart; onChoose: (part: PcPart) => void }) {
  const [query, setQuery] = useState('')
  const [onlyCompatible, setOnlyCompatible] = useState(true)
  const rows = parts
    .map(part => ({ part, reason: incompatibility(part, selected) }))
    .filter(({ part, reason }) => (!onlyCompatible || !reason) && part.name.toLowerCase().includes(query.trim().toLowerCase()))
  return <div className="border-t border-slate-100 bg-slate-50/60 p-4">
    <div className="flex flex-wrap items-center gap-3">
      <label className="flex flex-1 items-center gap-2 rounded-lg border border-slate-200 bg-white px-3"><Search size={16} className="text-slate-400" />
        <input value={query} onChange={e => setQuery(e.target.value)} placeholder="Tìm theo tên..." aria-label="Tìm linh kiện" className="w-full bg-transparent py-2 text-sm outline-none" /></label>
      <label className="flex items-center gap-2 text-sm text-slate-600"><input type="checkbox" checked={onlyCompatible} onChange={e => setOnlyCompatible(e.target.checked)} />Chỉ hiện linh kiện tương thích</label>
    </div>
    <ul className="mt-3 max-h-96 divide-y divide-slate-100 overflow-y-auto rounded-xl border border-slate-200 bg-white">
      {rows.length === 0 && <li className="p-4 text-center text-sm text-slate-500">Không có linh kiện phù hợp.</li>}
      {rows.map(({ part, reason }) => <li key={part.productId} className="flex items-center gap-3 p-3">
        <ProductImage src={part.imageUrl} alt="" className="h-12 w-12 shrink-0 rounded-lg object-contain" />
        <div className="min-w-0 flex-1">
          <p className="line-clamp-2 text-sm font-medium text-slate-800">{part.name}</p>
          <div className="mt-1 flex flex-wrap gap-1.5 text-xs">
            {specChips(part).map(c => <span key={c} className="rounded bg-slate-100 px-2 py-0.5 text-slate-600">{c}</span>)}
            {part.stockQuantity <= 0 && <span className="rounded bg-amber-50 px-2 py-0.5 text-amber-700">Tạm hết hàng</span>}
            {reason && <span className="rounded bg-red-50 px-2 py-0.5 text-red-700">{reason}</span>}
          </div>
        </div>
        <p className="shrink-0 text-sm font-bold text-orange-600">{formatVnd(part.price)}</p>
        <button type="button" onClick={() => onChoose(part)} disabled={current?.productId === part.productId}
          className="shrink-0 rounded-lg border border-blue-200 px-3 py-1.5 text-sm font-semibold text-blue-700 hover:bg-blue-50 disabled:border-slate-200 disabled:text-slate-400">
          {current?.productId === part.productId ? 'Đang chọn' : 'Chọn'}</button>
      </li>)}
    </ul>
  </div>
}

function SavedBuilds({ isAuthenticated, canSave, selection, onLoad }: {
  isAuthenticated: boolean; canSave: boolean; selection: PcBuildSelection; onLoad: (selection: PcBuildSelection) => void
}) {
  const [builds, setBuilds] = useState<SavedPcBuild[]>([])
  const [name, setName] = useState('')
  const [message, setMessage] = useState<{ ok: boolean; text: string } | null>(null)
  const [saving, setSaving] = useState(false)

  useEffect(() => {
    if (!isAuthenticated) { setBuilds([]); return }
    const controller = new AbortController()
    buildPcApi.myBuilds(controller.signal).then(setBuilds).catch(() => { /* Danh sách trống nếu lỗi. */ })
    return () => controller.abort()
  }, [isAuthenticated])

  if (!isAuthenticated) return <div className="rounded-2xl border border-slate-200 bg-white p-5 text-sm text-slate-600">
    <p><Link to="/login" className="font-semibold text-blue-700 hover:underline">Đăng nhập</Link> để lưu cấu hình. Cấu hình đang chọn vẫn được giữ trên máy này.</p>
  </div>

  const save = async (event: React.FormEvent) => {
    event.preventDefault()
    setSaving(true); setMessage(null)
    try {
      const saved = await buildPcApi.save(name.trim(), selection)
      setBuilds(list => [saved, ...list]); setName('')
      setMessage({ ok: true, text: 'Đã lưu cấu hình.' })
    } catch (error) { setMessage({ ok: false, text: errorMessage(error, 'Không lưu được cấu hình.') }) }
    finally { setSaving(false) }
  }
  const remove = async (id: number) => {
    try { await buildPcApi.remove(id); setBuilds(list => list.filter(b => b.id !== id)) }
    catch (error) { setMessage({ ok: false, text: errorMessage(error, 'Không xóa được cấu hình.') }) }
  }

  return <div className="rounded-2xl border border-slate-200 bg-white p-5">
    <form onSubmit={save} className="space-y-2">
      <label htmlFor="build-name" className="text-sm font-semibold text-slate-800">Lưu cấu hình</label>
      <div className="flex gap-2">
        <input id="build-name" value={name} onChange={e => setName(e.target.value)} maxLength={100} required placeholder="VD: PC gaming 30 triệu"
          className="min-w-0 flex-1 rounded-lg border border-slate-200 px-3 py-2 text-sm outline-none focus:border-blue-400" />
        <button type="submit" disabled={!canSave || saving || !name.trim()} className="inline-flex items-center gap-1.5 rounded-lg bg-slate-900 px-3 py-2 text-sm font-semibold text-white disabled:bg-slate-300"><Save size={15} />Lưu</button>
      </div>
      {!canSave && <p className="text-xs text-slate-400">Chỉ lưu được cấu hình tương thích.</p>}
      {message && <p role="status" className={`text-sm ${message.ok ? 'text-emerald-700' : 'text-red-700'}`}>{message.text}</p>}
    </form>
    {builds.length > 0 && <ul className="mt-4 divide-y divide-slate-100 border-t border-slate-100">
      {builds.map(build => <li key={build.id} className="flex items-center gap-2 py-3">
        <div className="min-w-0 flex-1">
          <p className="truncate text-sm font-semibold text-slate-800">{build.buildName}</p>
          <p className="text-xs text-slate-500">{build.components.length} linh kiện · {formatVnd(build.totalPrice)}</p>
        </div>
        <button type="button" onClick={() => onLoad(build.selection)} className="rounded-lg border border-slate-200 px-2.5 py-1 text-xs font-semibold text-blue-700 hover:bg-blue-50">Mở</button>
        <button type="button" onClick={() => remove(build.id)} aria-label={`Xóa ${build.buildName}`} className="rounded-lg px-2 py-1 text-slate-400 hover:text-red-700"><Trash2 size={15} /></button>
      </li>)}
    </ul>}
  </div>
}
