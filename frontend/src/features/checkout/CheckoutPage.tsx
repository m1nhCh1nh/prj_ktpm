'use client'

import { CreditCard, FlaskConical, Truck, TriangleAlert } from 'lucide-react'
import Link from 'next/link'
import { useEffect, useRef, useState } from 'react'
import { ProductImage } from '@/shared/ProductImage'
import { useAuth } from '@/shared/useAuth'
import { EMPTY_RECIPIENT, clearCart, setPaymentMethod, setRecipient, setShippingMethod, useCart } from './cartStore'
import { errorMessage, fetchCheckoutOptions, fetchLastRecipient, hasServerResponse, newIdempotencyKey, placeOrder } from './checkoutApi'
import { formatVnd } from './format'
import { OrderSummary } from './OrderSummary'
import { PaymentResult } from './PaymentResult'
import { RecipientForm, normalizePhone, validateRecipient } from './RecipientForm'
import type { CheckoutOptions, PlaceOrderResult } from './types'
import { useCheckoutPricing } from './useCheckoutPricing'
import { VoucherBox } from './VoucherBox'

const LAST_ORDER_KEY = 'electroshop.lastOrder'

export function CheckoutPage() {
  const { items, voucherCode, shippingMethod, paymentMethod, recipient } = useCart()
  const { user, isAuthenticated, loading: authLoading } = useAuth()
  const [options, setOptions] = useState<CheckoutOptions | null>(null)
  const [optionsError, setOptionsError] = useState('')
  const [placed, setPlaced] = useState<PlaceOrderResult | null>(null)
  const [restored, setRestored] = useState(false)
  const [submitting, setSubmitting] = useState(false)
  const [submitError, setSubmitError] = useState('')
  const [showErrors, setShowErrors] = useState(false)
  const idempotencyKey = useRef(newIdempotencyKey())
  const { quote, loading, error, refresh } = useCheckoutPricing({ items, voucherCode, shippingMethod, paymentMethod }, isAuthenticated)

  useEffect(() => {
    try {
      const stored = sessionStorage.getItem(LAST_ORDER_KEY)
      if (stored) setPlaced(JSON.parse(stored) as PlaceOrderResult)
    } catch { /* Bỏ qua dữ liệu lỗi. */ }
    setRestored(true)
  }, [])

  useEffect(() => {
    const controller = new AbortController()
    fetchCheckoutOptions(controller.signal).then(setOptions).catch(reason => { const message = errorMessage(reason); if (message) setOptionsError(message) })
    return () => controller.abort()
  }, [])

  // Điền sẵn: ưu tiên địa chỉ đơn gần nhất, nếu chưa có thì lấy họ tên tài khoản. Không ghi đè dữ liệu khách đã nhập.
  useEffect(() => {
    if (!isAuthenticated || recipient.addressLine || recipient.fullName) return
    const controller = new AbortController()
    fetchLastRecipient(controller.signal)
      .then(last => setRecipient(last ?? { ...EMPTY_RECIPIENT, fullName: user?.fullName ?? '' }))
      .catch(() => { if (!controller.signal.aborted) setRecipient({ ...EMPTY_RECIPIENT, fullName: user?.fullName ?? '' }) })
    return () => controller.abort()
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [isAuthenticated, user?.id])

  function finish() { sessionStorage.removeItem(LAST_ORDER_KEY); setPlaced(null) }

  if (!restored || authLoading) return <p className="mx-auto max-w-7xl px-4 py-16 text-center text-slate-500">Đang tải...</p>
  if (placed) return <PaymentResult result={placed} onDone={finish} />

  if (!isAuthenticated) return <section className="mx-auto max-w-lg px-5 py-20 text-center">
    <h1 className="text-2xl font-bold text-slate-900">Đăng nhập để thanh toán</h1>
    <p className="mt-2 text-slate-500">Giỏ hàng của bạn vẫn được giữ nguyên sau khi đăng nhập.</p>
    <Link href="/login?next=/checkout" className="mt-7 inline-flex rounded-xl bg-blue-700 px-6 py-3 text-sm font-bold text-white hover:bg-blue-800">Đăng nhập</Link>
  </section>

  if (items.length === 0) return <section className="mx-auto max-w-lg px-5 py-20 text-center">
    <h1 className="text-2xl font-bold text-slate-900">Chưa có sản phẩm để thanh toán</h1>
    <Link href="/" className="mt-7 inline-flex rounded-xl bg-blue-700 px-6 py-3 text-sm font-bold text-white hover:bg-blue-800">Chọn sản phẩm</Link>
  </section>

  const recipientErrors = showErrors ? validateRecipient(recipient) : {}
  const canSubmit = !!quote?.canPlaceOrder && !loading && !submitting && !!paymentMethod

  async function submit() {
    if (!quote || !canSubmit) return
    if (Object.keys(validateRecipient(recipient)).length > 0) {
      setShowErrors(true)
      document.getElementById('recipient-form')?.scrollIntoView({ behavior: 'smooth', block: 'center' })
      return
    }
    setSubmitting(true); setSubmitError('')
    try {
      const result = await placeOrder({ items, voucherCode, shippingMethod, paymentMethod }, { ...recipient, phone: normalizePhone(recipient.phone) }, quote.finalTotal, idempotencyKey.current)
      try { sessionStorage.setItem(LAST_ORDER_KEY, JSON.stringify(result)) } catch { /* Không lưu được: vẫn hiển thị kết quả. */ }
      clearCart(); setPlaced(result); idempotencyKey.current = newIdempotencyKey()
    } catch (reason) {
      setSubmitError(errorMessage(reason))
      // Chỉ đổi khóa khi máy chủ đã phản hồi lỗi; mất mạng giữa chừng thì giữ khóa để thử lại không tạo đơn trùng.
      if (hasServerResponse(reason)) idempotencyKey.current = newIdempotencyKey()
      refresh()
    } finally { setSubmitting(false) }
  }

  return <section className="mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-8">
    <h1 className="mb-6 text-2xl font-bold tracking-tight text-slate-900">Thanh toán</h1>
    {(optionsError || error) && <p role="alert" className="mb-4 flex items-center gap-2 rounded-lg border border-amber-200 bg-amber-50 p-3 text-sm text-amber-800"><TriangleAlert size={16} />{optionsError || error}</p>}
    <div className="grid items-start gap-6 lg:grid-cols-[1fr_400px]">
      <div className="space-y-6">
        <RecipientForm value={recipient} errors={recipientErrors} onChange={setRecipient} />

        <Card icon={<Truck size={18} />} title="Phương thức vận chuyển">
          <div className="grid gap-3 sm:grid-cols-2" role="radiogroup" aria-label="Phương thức vận chuyển">
            {(options?.shipping ?? []).map(option => <Choice key={option.code} checked={shippingMethod === option.code} onSelect={() => setShippingMethod(option.code)}
              title={option.label} subtitle={option.estimatedDelivery}
              note={option.freeShippingThreshold ? `${formatVnd(option.fee)} · miễn phí từ ${formatVnd(option.freeShippingThreshold)}` : formatVnd(option.fee)} />)}
          </div>
        </Card>

        <Card icon={<CreditCard size={18} />} title="Phương thức thanh toán">
          <div className="grid gap-3 sm:grid-cols-3" role="radiogroup" aria-label="Phương thức thanh toán">
            {(options?.payment ?? []).map(option => <Choice key={option.method} checked={paymentMethod === option.method} onSelect={() => setPaymentMethod(option.method)}
              title={option.label} subtitle={option.description}
              badge={option.isSimulated ? <span className="mt-2 inline-flex items-center gap-1 rounded-full bg-blue-50 px-2 py-0.5 text-[11px] font-semibold text-blue-700"><FlaskConical size={11} />Giả lập</span> : undefined} />)}
          </div>
        </Card>

        <Card title="Sản phẩm">
          <ul className="divide-y divide-slate-100">
            {(quote?.lines ?? []).map(line => <li key={`${line.productId}-${line.addonServicesSummary ?? ''}`} className="flex gap-3 py-3 first:pt-0 last:pb-0">
              <ProductImage src={line.imageUrl} alt={line.name} className="h-16 w-16 shrink-0 rounded-lg border border-slate-100 object-contain p-1" />
              <div className="min-w-0 flex-1 text-sm"><p className="line-clamp-2 font-medium text-slate-900">{line.name}</p>
                {line.addonServicesSummary && <p className="text-xs text-slate-500">Dịch vụ: {line.addonServicesSummary}</p>}
                {line.warning && <p className="text-xs font-medium text-amber-700">{line.warning}</p>}
                <p className="text-slate-500">{formatVnd(line.unitPrice)} × {line.quantity}</p></div>
              <p className="text-sm font-bold text-slate-900">{formatVnd(line.lineTotal)}</p>
            </li>)}
          </ul>
          <Link href="/cart" className="mt-4 inline-block text-sm font-semibold text-blue-700 hover:underline">← Chỉnh sửa giỏ hàng</Link>
        </Card>
      </div>

      <aside className="space-y-5 rounded-2xl border border-slate-200 bg-white p-5 lg:sticky lg:top-6">
        <h2 className="font-bold text-slate-900">Tóm tắt đơn hàng</h2>
        <VoucherBox code={voucherCode} result={quote?.voucher ?? null} loading={loading} authenticated next="/checkout" />
        {quote ? <OrderSummary quote={quote} loading={loading} /> : <p className="text-sm text-slate-500">Đang tính giá...</p>}
        {submitError && <p role="alert" className="rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700">{submitError}</p>}
        {quote && quote.warnings.length > 0 && !submitError && <ul role="alert" className="space-y-1 rounded-lg border border-amber-200 bg-amber-50 p-3 text-sm text-amber-800">{quote.warnings.map(w => <li key={w}>{w}</li>)}</ul>}
        <button type="button" onClick={submit} disabled={!canSubmit} className="w-full rounded-xl bg-blue-700 px-6 py-3.5 text-sm font-bold text-white transition hover:bg-blue-800 disabled:cursor-not-allowed disabled:bg-slate-300">
          {submitting ? 'Đang đặt hàng...' : quote ? `Đặt hàng · ${formatVnd(quote.finalTotal)}` : 'Đặt hàng'}
        </button>
        <p className="text-center text-xs text-slate-400">Bằng việc đặt hàng, bạn đồng ý với điều khoản mua hàng của ElectroShop.</p>
      </aside>
    </div>
  </section>
}

function Card({ title, icon, children }: { title: string; icon?: React.ReactNode; children: React.ReactNode }) {
  return <div className="rounded-2xl border border-slate-200 bg-white p-5">
    <h2 className="mb-4 flex items-center gap-2 font-bold text-slate-900">{icon}{title}</h2>{children}
  </div>
}

function Choice({ checked, onSelect, title, subtitle, note, badge }: {
  checked: boolean; onSelect: () => void; title: string; subtitle: string; note?: string; badge?: React.ReactNode
}) {
  return <button type="button" role="radio" aria-checked={checked} onClick={onSelect}
    className={`rounded-xl border-2 p-4 text-left transition ${checked ? 'border-blue-600 bg-blue-50/60' : 'border-slate-200 hover:border-slate-300'}`}>
    <span className="block font-semibold text-slate-900">{title}</span>
    <span className="mt-1 block text-xs leading-5 text-slate-500">{subtitle}</span>
    {note && <span className="mt-2 block text-sm font-semibold text-slate-800">{note}</span>}
    {badge}
  </button>
}
