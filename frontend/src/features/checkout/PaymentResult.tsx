import { CheckCircle2, Copy, FlaskConical, TriangleAlert } from 'lucide-react'
import { Link } from 'react-router-dom'
import { useEffect, useState } from 'react'
import { orderError, ordersApi } from '../orders/ordersApi'
import { statusLabels, type OrderStatus } from '../orders/orderTypes'
import { formatVnd } from './format'
import { OrderSummary } from './OrderSummary'
import type { PlaceOrderResult } from './types'

export function PaymentResult({ result, onDone }: { result: PlaceOrderResult; onDone: () => void }) {
  const { payment, quote } = result
  const failed = payment.status === 'Failed'
  const [qrBroken, setQrBroken] = useState(false)
  const [orderStatus, setOrderStatus] = useState<OrderStatus | null>(null)
  const [orderStatusError, setOrderStatusError] = useState<string | null>(null)

  useEffect(() => {
    if (payment.method !== 'SePay') return
    const controller = new AbortController()
    let timer: number | undefined

    const refreshStatus = async () => {
      try {
        const order = await ordersApi.detail(result.orderId, controller.signal)
        setOrderStatus(order.status)
        setOrderStatusError(null)
        if (order.status === 'Pending') timer = window.setTimeout(() => void refreshStatus(), 10_000)
      } catch (error) {
        if (controller.signal.aborted) return
        setOrderStatusError(orderError(error))
        timer = window.setTimeout(() => void refreshStatus(), 15_000)
      }
    }

    void refreshStatus()
    return () => {
      controller.abort()
      if (timer !== undefined) window.clearTimeout(timer)
    }
  }, [payment.method, result.orderId])

  const displayedStatus = payment.method === 'SePay'
    ? orderStatus ? statusLabels[orderStatus] : 'Chờ thanh toán'
    : 'Chờ xác nhận'

  return <section className="mx-auto max-w-4xl px-4 py-10 sm:px-6">
    <div className="text-center">
      {failed ? <TriangleAlert size={52} className="mx-auto text-amber-500" /> : <CheckCircle2 size={52} className="mx-auto text-emerald-600" />}
      <h1 className="mt-4 text-2xl font-bold text-slate-900">{failed ? 'Đơn hàng đã được tạo' : 'Đặt hàng thành công!'}</h1>
      <p className="mt-2 text-slate-500">Mã đơn hàng <span className="font-bold text-slate-900">#{result.orderId}</span> · trạng thái <span className="font-semibold text-amber-700">{displayedStatus}</span></p>
    </div>

    <div className="mt-8 grid items-start gap-6 md:grid-cols-[1fr_340px]">
      <div className="rounded-2xl border border-slate-200 bg-white p-6">
        {failed && <p role="alert" className="rounded-lg border border-amber-200 bg-amber-50 p-4 text-sm text-amber-800">{payment.message}</p>}

        {!failed && payment.kind === 'QrImage' && <>
          <h2 className="font-bold text-slate-900">{payment.method === 'SePay' ? 'Quét mã QR để thanh toán qua SePay' : 'Quét mã QR để chuyển khoản'}</h2>
          <div className="mt-4 flex flex-col items-center gap-5 sm:flex-row sm:items-start">
            {payment.qrImageUrl && !qrBroken
              ? <img src={payment.qrImageUrl} alt="Mã QR chuyển khoản VietQR" width={224} height={224} onError={() => setQrBroken(true)} className="h-56 w-56 rounded-xl border border-slate-200 bg-white object-contain" />
              : <p className="flex h-56 w-56 items-center justify-center rounded-xl border border-dashed border-slate-300 p-4 text-center text-sm text-slate-500">Không tải được ảnh QR. Hãy chuyển khoản thủ công theo thông tin bên cạnh.</p>}
            <dl className="w-full space-y-3 text-sm">
              {payment.bank && <>
                <Field label="Ngân hàng" value={payment.bank.bankName} />
                <Field label="Số tài khoản" value={payment.bank.accountNo} copy />
                <Field label="Chủ tài khoản" value={payment.bank.accountName} />
              </>}
              <Field label="Số tiền" value={formatVnd(payment.amount)} copyValue={String(Math.round(payment.amount))} />
              {payment.transferNote && <Field label="Nội dung chuyển khoản" value={payment.transferNote} copy />}
            </dl>
          </div>
          <p className="mt-5 text-xs leading-5 text-slate-500">{payment.message}{payment.expiresAtUtc && ` Mã QR có hiệu lực đến ${new Date(payment.expiresAtUtc).toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' })}.`}</p>
          {payment.method === 'SePay' && orderStatusError && <p role="alert" className="mt-3 text-xs text-amber-700">Không cập nhật được trạng thái đơn: {orderStatusError}</p>}
        </>}

        {!failed && payment.kind === 'Simulated' && <>
          <h2 className="font-bold text-slate-900">Giao dịch {payment.method === 'MoMo' ? 'MoMo' : 'VNPay'}</h2>
          <p className="mt-3 flex items-start gap-2 rounded-lg bg-blue-50 p-3 text-sm text-blue-800"><FlaskConical size={18} className="mt-0.5 shrink-0" />Môi trường thử nghiệm: giao dịch được giả lập, không có tiền thật bị trừ.</p>
          <dl className="mt-4 space-y-3 text-sm">
            <Field label="Mã giao dịch" value={payment.reference} copy />
            <Field label="Số tiền" value={formatVnd(payment.amount)} />
            {payment.transferNote && <Field label="Nội dung" value={payment.transferNote} />}
          </dl>
          <p className="mt-5 text-xs leading-5 text-slate-500">{payment.message}</p>
        </>}
      </div>

      <aside className="rounded-2xl border border-slate-200 bg-white p-6">
        <h2 className="mb-3 font-bold text-slate-900">Giao tới</h2>
        <address className="mb-5 border-b border-slate-100 pb-5 text-sm leading-6 text-slate-600 not-italic">
          <span className="font-semibold text-slate-900">{result.recipient.fullName}</span> · {result.recipient.phone}<br />
          {result.recipient.addressLine}, {result.recipient.ward}, {result.recipient.district}, {result.recipient.province}
          {result.recipient.note && <><br /><span className="text-slate-400">Ghi chú: {result.recipient.note}</span></>}
        </address>
        {quote.warnings.length > 0 && <ul role="alert" className="mb-4 space-y-1 rounded-lg bg-amber-50 p-3 text-xs text-amber-800">{quote.warnings.map(w => <li key={w}>{w}</li>)}</ul>}
        <h2 className="mb-4 font-bold text-slate-900">Chi tiết đơn hàng</h2>
        <ul className="mb-4 space-y-2 border-b border-slate-100 pb-4 text-sm">
          {quote.lines.map(line => <li key={`${line.productId}-${line.addonServicesSummary ?? ''}`} className="flex justify-between gap-3"><span className="line-clamp-2 text-slate-600">{line.name} × {line.quantity}</span><span className="shrink-0 font-medium">{formatVnd(line.lineTotal)}</span></li>)}
        </ul>
        <OrderSummary quote={quote} />
      </aside>
    </div>

    <div className="mt-8 flex flex-wrap justify-center gap-3">
      <Link to="/orders" onClick={onDone} className="rounded-xl bg-blue-700 px-6 py-3 text-sm font-bold text-white hover:bg-blue-800">Xem đơn hàng của tôi</Link>
      <Link to="/" onClick={onDone} className="rounded-xl border border-slate-300 bg-white px-6 py-3 text-sm font-semibold text-slate-700 hover:bg-slate-50">Tiếp tục mua sắm</Link>
    </div>
  </section>
}

function Field({ label, value, copy, copyValue }: { label: string; value: string; copy?: boolean; copyValue?: string }) {
  const [copied, setCopied] = useState(false)
  const text = copyValue ?? value
  async function copyToClipboard() {
    try { await navigator.clipboard.writeText(text); setCopied(true); setTimeout(() => setCopied(false), 1500) } catch { /* Trình duyệt chặn clipboard: người dùng tự chép. */ }
  }
  return <div className="flex items-center justify-between gap-3 rounded-lg bg-slate-50 px-3 py-2.5">
    <div className="min-w-0"><dt className="text-xs text-slate-500">{label}</dt><dd className="font-semibold break-words text-slate-900">{value}</dd></div>
    {(copy || copyValue) && <button type="button" onClick={copyToClipboard} aria-label={`Sao chép ${label}`} className="inline-flex shrink-0 items-center gap-1 rounded-md px-2 py-1 text-xs font-semibold text-blue-700 hover:bg-blue-50"><Copy size={14} />{copied ? 'Đã chép' : 'Chép'}</button>}
  </div>
}
