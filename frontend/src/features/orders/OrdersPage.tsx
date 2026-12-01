import { ArrowLeft, Check, Package, RefreshCw, Truck, XCircle } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { useAuth } from '@/shared/useAuth'
import { OrderNotificationBell } from './OrderNotificationBell'
import { ordersApi, orderError } from './ordersApi'
import { formatDate, money, statusLabels, statusStyles, type OrderDetail, type OrderStatus, type OrderSummary } from './orderTypes'

export function OrdersPage() {
  const { user } = useAuth()
  const [params] = useSearchParams()
  const idText = params.get('id')
  const id = idText === null ? null : Number(idText)
  if (!user) return <section className="mx-auto max-w-2xl px-4 py-20 text-center">
    <Package className="mx-auto text-blue-700" size={48} />
    <h1 className="mt-5 text-3xl font-black">Đăng nhập để xem đơn hàng</h1>
    <p className="mt-3 text-slate-600">Theo dõi đơn hàng và thông báo của bạn tại đây.</p>
    <Link to="/login" className="mt-6 inline-block rounded-xl bg-blue-700 px-6 py-3 font-bold text-white">Đăng nhập</Link>
  </section>
  return <OrdersContent key={user.id + ':' + (idText ?? '')} id={id} />
}

function OrdersContent({ id }: { id: number | null }) {
  const [orders, setOrders] = useState<OrderSummary[]>([])
  const [detail, setDetail] = useState<OrderDetail | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [refresh, setRefresh] = useState(0)
  const [filter, setFilter] = useState<OrderStatus | 'all'>('all')
  const [confirm, setConfirm] = useState(false)
  const [submitting, setSubmitting] = useState(false)
  const [actionError, setActionError] = useState('')
  const [message, setMessage] = useState('')

  useEffect(() => {
    const controller = new AbortController()
    const load = async () => {
      try {
        if (id === null) {
          const result = await ordersApi.list(controller.signal)
          if (!controller.signal.aborted) setOrders(result)
        } else {
          if (!Number.isSafeInteger(id) || id <= 0) throw new Error('Mã đơn hàng không hợp lệ.')
          const result = await ordersApi.detail(id, controller.signal)
          if (!controller.signal.aborted) setDetail(result)
        }
        if (!controller.signal.aborted) setError('')
      } catch (err) {
        if (!controller.signal.aborted) setError(orderError(err))
      } finally {
        if (!controller.signal.aborted) setLoading(false)
      }
    }
    void load()
    return () => controller.abort()
  }, [id, refresh])

  const reload = () => { setLoading(true); setRefresh((v) => v + 1) }
  const cancel = async () => {
    if (!detail?.allowedActions.includes('cancel') || submitting) return
    setSubmitting(true); setActionError(''); setMessage('')
    try {
      await ordersApi.cancel(detail.id)
      setConfirm(false); setMessage('Đơn hàng đã được hủy thành công.'); reload()
    } catch (err) {
      setActionError(orderError(err)); setConfirm(false); reload()
    } finally { setSubmitting(false) }
  }
  const filtered = orders.filter((order) => filter === 'all' || order.status === filter)

  return <section className="mx-auto max-w-6xl px-4 py-10 sm:px-6">
    <div className="mb-7 flex flex-wrap items-center justify-between gap-4">
      <div>
        {id !== null && <Link to="/orders" className="mb-3 inline-flex items-center gap-2 text-sm font-semibold text-blue-700"><ArrowLeft size={16} /> Lịch sử đơn hàng</Link>}
        <p className="text-xs font-bold uppercase tracking-widest text-blue-700">Tài khoản của bạn</p>
        <h1 className="mt-2 text-3xl font-black text-slate-900">{id === null ? 'Đơn hàng của tôi' : 'Chi tiết đơn hàng'}</h1>
        <p className="mt-2 text-sm text-slate-500">Theo dõi trạng thái và quản lý các đơn hàng đã đặt.</p>
      </div>
      <div className="flex gap-2">
        <button type="button" onClick={reload} disabled={loading || submitting} aria-label="Tải lại đơn hàng" className="rounded-xl border border-slate-200 bg-white p-3 text-slate-600 hover:bg-blue-50 disabled:opacity-50"><RefreshCw size={21} /></button>
        <OrderNotificationBell refresh={refresh} />
      </div>
    </div>
    {message && <p role="status" className="mb-4 rounded-xl bg-emerald-50 p-4 text-emerald-800">{message}</p>}
    {actionError && <p role="alert" className="mb-4 rounded-xl bg-red-50 p-4 text-red-700">{actionError}</p>}
    {loading ? <p role="status" className="rounded-2xl bg-white p-8 text-center text-slate-500">Đang tải đơn hàng...</p> :
      error ? <div role="alert" className="rounded-2xl bg-red-50 p-6 text-red-800"><p>{error}</p><button onClick={reload} className="mt-3 font-bold underline">Thử lại</button></div> :
      id === null ? <>
        <label className="mb-4 flex items-center gap-3 text-sm font-semibold text-slate-700">Trạng thái
          <select value={filter} onChange={(event) => setFilter(event.target.value as OrderStatus | 'all')} className="rounded-xl border border-slate-200 bg-white px-3 py-2">
            <option value="all">Tất cả</option>{Object.entries(statusLabels).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
          </select>
        </label>
        {filtered.length === 0 ? <div className="rounded-2xl border border-dashed border-slate-300 bg-white p-12 text-center">
          <Package className="mx-auto text-slate-400" size={42} /><h2 className="mt-3 text-lg font-bold">{orders.length ? 'Không có đơn ở trạng thái này' : 'Bạn chưa có đơn hàng'}</h2>
          {!orders.length && <Link to="/" className="mt-4 inline-block rounded-xl bg-blue-700 px-5 py-3 font-bold text-white">Khám phá sản phẩm</Link>}
        </div> : <div className="space-y-3">{filtered.map((order) => <Link key={order.id} to={'/orders?id=' + order.id}
          className="flex flex-wrap items-center justify-between gap-4 rounded-2xl border border-slate-200 bg-white p-5 hover:border-blue-300">
          <div className="min-w-0"><p className="break-all font-bold text-blue-700">{order.orderCode}</p><p className="mt-1 text-sm text-slate-500">{formatDate(order.createdAt)} · {order.itemCount} sản phẩm</p></div>
          <div className="flex flex-wrap items-center gap-4"><Status status={order.status} /><span className="font-black">{money(order.finalTotal)}</span><span className="text-sm font-semibold text-blue-700">Xem chi tiết →</span></div>
        </Link>)}</div>}
      </> : detail && <>
        <div className="grid gap-5 lg:grid-cols-[1fr_340px]">
          <div className="space-y-5">
            <article className="rounded-2xl border border-slate-200 bg-white p-5 sm:p-6">
              <div className="flex flex-wrap items-center justify-between gap-3"><h2 className="break-all font-bold">{detail.orderCode}</h2><Status status={detail.status} /></div>
              <p className="mt-2 text-sm text-slate-500">Đặt lúc {formatDate(detail.createdAt)}</p>
              <Timeline detail={detail} />
            </article>
            <article className="rounded-2xl border border-slate-200 bg-white p-5 sm:p-6">
              <h2 className="text-lg font-black">Sản phẩm</h2>
              {detail.items.map((item) => <div key={item.id} className="flex gap-3 border-b border-slate-100 py-4 last:border-0">
                <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-xl bg-blue-50 text-blue-700"><Package size={22} /></div>
                <div className="min-w-0 flex-1"><Link to={'/products/' + item.productId} className="font-semibold text-blue-700">{item.productName}</Link>
                  {item.addonServicesSummary && <p className="text-xs text-slate-500">{item.addonServicesSummary}</p>}
                  <p className="mt-1 text-sm text-slate-500">{money(item.unitPrice)} × {item.quantity}</p></div>
                <p className="font-bold">{money(item.lineTotal)}</p>
              </div>)}
            </article>
            <article className="rounded-2xl border border-slate-200 bg-white p-5 sm:p-6">
              <h2 className="mb-4 text-lg font-black">Lịch sử trạng thái</h2>
              <ol className="space-y-4 border-l-2 border-blue-100 pl-5">{[...detail.histories].reverse().map((entry) => <li key={entry.id}>
                <p className="font-semibold">{statusLabels[entry.newStatus]}</p><p className="text-sm text-slate-500">{formatDate(entry.changedAt)}</p>
                {entry.note && <p className="mt-1 text-sm text-slate-600">{entry.note}</p>}
              </li>)}</ol>
            </article>
          </div>
          <aside className="h-fit rounded-2xl border border-slate-200 bg-white p-5">
            <h2 className="text-lg font-black">Thanh toán</h2>
            <dl className="mt-4 space-y-3 text-sm">
              {([['Tạm tính', detail.subTotal], ['Giảm giá', -detail.discountAmount], ['Thuế VAT', detail.vatAmount], ['Phí giao hàng', detail.shippingFee]] as [string, number][]).map(([label, amount]) =>
                <div key={label} className="flex justify-between gap-2"><dt className="text-slate-500">{label}</dt><dd className="font-semibold">{money(amount)}</dd></div>)}
              <div className="flex justify-between gap-2 border-t border-slate-200 pt-4"><dt className="font-bold">Tổng cộng</dt><dd className="text-lg font-black text-blue-700">{money(detail.finalTotal)}</dd></div>
              <div className="flex justify-between gap-2"><dt className="text-slate-500">Phương thức</dt><dd>{detail.paymentMethod}</dd></div>
            </dl>
            <button disabled={!detail.allowedActions.includes('cancel') || submitting} onClick={() => setConfirm(true)}
              className="mt-6 w-full rounded-xl border border-red-200 px-4 py-3 font-bold text-red-700 hover:bg-red-50 disabled:cursor-not-allowed disabled:border-slate-200 disabled:text-slate-400">Hủy đơn hàng</button>
            {!detail.allowedActions.includes('cancel') && <p className="mt-2 text-xs text-slate-500">Không thể hủy ở trạng thái hiện tại.</p>}
            {confirm && <div role="group" aria-label="Xác nhận hủy đơn" className="mt-3 rounded-xl bg-red-50 p-3">
              <p className="text-sm text-red-800">Bạn chắc chắn muốn hủy đơn hàng? Thao tác không thể hoàn tác.</p>
              <div className="mt-3 flex gap-2"><button onClick={cancel} disabled={submitting} className="rounded-lg bg-red-700 px-3 py-2 text-sm font-bold text-white disabled:opacity-50">{submitting ? 'Đang hủy...' : 'Xác nhận'}</button>
                <button onClick={() => setConfirm(false)} disabled={submitting} className="rounded-lg bg-white px-3 py-2 text-sm font-semibold">Quay lại</button></div>
            </div>}
          </aside>
        </div>
      </>}
  </section>
}

function Status({ status }: { status: OrderStatus }) {
  return <span className={'inline-flex rounded-full px-3 py-1 text-xs font-bold ' + statusStyles[status]}>{statusLabels[status]}</span>
}

function Timeline({ detail }: { detail: OrderDetail }) {
  const steps: OrderStatus[] = ['Pending', 'Confirmed', 'Shipping', 'Delivered']
  const completed = new Set(detail.histories.map((entry) => entry.newStatus))
  completed.add(detail.status)
  return <div className="mt-6">
    <ol className="grid grid-cols-2 gap-3 sm:grid-cols-4">
      {steps.map((step) => <li key={step} className={'rounded-xl border p-3 ' + (completed.has(step) ? 'border-blue-200 bg-blue-50 text-blue-800' : 'border-slate-200 text-slate-400')}>
        {completed.has(step) ? <Check size={22} /> : step === 'Shipping' ? <Truck size={22} /> : <Package size={22} />}
        <p className="mt-2 text-sm font-semibold">{statusLabels[step]}</p>
      </li>)}
    </ol>
    {detail.status === 'Cancelled' && <p className="mt-3 flex items-center gap-2 rounded-xl bg-red-50 p-3 text-sm font-semibold text-red-700"><XCircle size={20} /> Đơn hàng đã hủy</p>}
  </div>
}
