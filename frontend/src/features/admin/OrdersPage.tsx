import { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { apiClient } from '@/shared/apiClient'
import { errorMessage, read } from './adminApi'
import { DemoNotice, Notice, Pagination, Status } from './components'
import { dateTime, money, statuses, type Order, type OrderPage } from './types'

export function OrdersPage() {
  const [params] = useSearchParams()
  const [data, setData] = useState<OrderPage | null>(null); const [page, setPage] = useState(1)
  const [query, setQuery] = useState(''); const [search, setSearch] = useState(''); const [status, setStatus] = useState('')
  const [selected, setSelected] = useState<Order | null>(null); const [target, setTarget] = useState(''); const [note, setNote] = useState('')
  const [error, setError] = useState(''); const [success, setSuccess] = useState(''); const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false); const [refresh, setRefresh] = useState(0)
  useEffect(() => {
    const controller = new AbortController(); setLoading(true); setError('')
    const query = new URLSearchParams({ q: search, status, page: String(page), pageSize: '10' })
    read<OrderPage>('orders?' + query, controller.signal).then(setData)
      .catch(e => { if (!controller.signal.aborted) setError(errorMessage(e)) })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [page, search, status, refresh])

  useEffect(() => {
    const timer = window.setTimeout(() => {
      const next = query.trim()
      if (next !== search) {
        setSearch(next)
        setPage(1)
      }
    }, 250)
    return () => window.clearTimeout(timer)
  }, [query, search])

  useEffect(() => {
    const orderId = params.get('order')
    if (!orderId || !/^\d+$/.test(orderId)) return
    const controller = new AbortController()
    read<Order>('orders/' + orderId, controller.signal).then(order => { setSelected(order); setTarget(order.allowedActions[0] ?? '') })
      .catch(e => { if (!controller.signal.aborted) setError(errorMessage(e)) })
    return () => controller.abort()
  }, [params])
  function open(order: Order) { setSelected(order); setTarget(order.allowedActions[0] ?? ''); setNote(''); setSuccess(''); setError('') }
  async function update() {
    if (!selected || !target || !window.confirm(`Chuyển đơn ${selected.orderCode} sang "${statuses[target]}"?`)) return
    setSaving(true); setError(''); setSuccess('')
    try {
      await apiClient.patch(`/admin/orders/${selected.id}/state`, { targetState: target, note: note.trim() || null })
      const order = await read<Order>('orders/' + selected.id)
      setSelected(order); setTarget(order.allowedActions[0] ?? ''); setNote(''); setRefresh(v => v + 1)
      setSuccess('Đã cập nhật trạng thái đơn hàng.')
    } catch (e) { setError(errorMessage(e)) } finally { setSaving(false) }
  }
  return <><h1>Đơn hàng</h1><p className="subtitle">Xem chi tiết, duyệt đơn và theo dõi lịch sử xử lý.</p>
    <Notice error={error} success={success} />{data?.isDemo && <DemoNotice />}
    {selected && <section className="panel mb-6" aria-label="Chi tiết đơn hàng">
      <div className="mb-4 flex items-center justify-between"><h2>Chi tiết {selected.orderCode}</h2><button className="btn" onClick={() => setSelected(null)}>Đóng</button></div>
      <div className="mb-4 grid gap-3 text-sm sm:grid-cols-2"><p><strong>Khách hàng:</strong> {selected.customerName}<br />{selected.email}</p><p><strong>Ngày đặt:</strong> {dateTime(selected.createdAt)}<br /><strong>Thanh toán:</strong> {selected.paymentMethod}</p></div>
      <div className="table-wrap"><table><thead><tr><th>Sản phẩm</th><th>Số lượng</th><th>Đơn giá</th><th>Thành tiền</th></tr></thead><tbody>{selected.items.map((item, i) => <tr key={i}><td>{item.productName}</td><td>{item.quantity}</td><td>{money(item.unitPrice)}</td><td>{money(item.quantity * item.unitPrice)}</td></tr>)}</tbody></table></div>
      <p className="my-4 font-semibold">Tổng thanh toán: {money(selected.finalTotal)}</p>
      <h3 className="mb-2 font-semibold">Lịch sử trạng thái</h3>
      <ol className="mb-5 space-y-2 text-sm">{selected.history.map((entry, i) => <li key={i} className="flex flex-wrap items-center gap-2"><Status value={entry.status} /><span>{dateTime(entry.changedAt)}</span>{entry.note && <span className="text-slate-500">· {entry.note}</span>}</li>)}</ol>
      {selected.allowedActions.length ? <form className="flex flex-wrap items-end gap-3" onSubmit={e => { e.preventDefault(); void update() }}>
        <label className="field">Chuyển trạng thái<select value={target} onChange={e => setTarget(e.target.value)}>{selected.allowedActions.map(value => <option key={value} value={value}>{statuses[value]}</option>)}</select></label>
        <label className="field flex-1">Ghi chú<input value={note} onChange={e => setNote(e.target.value)} maxLength={500} placeholder="Ghi chú xử lý (không bắt buộc)" /></label>
        <button className="btn btn-primary" disabled={saving || !target}>{saving ? 'Đang cập nhật...' : 'Cập nhật trạng thái'}</button>
      </form> : <p className="text-sm text-slate-500">Đơn hàng đã kết thúc, không còn thao tác chuyển trạng thái.</p>}
    </section>}
    <section className="panel"><form onSubmit={e => e.preventDefault()} className="mb-5 flex flex-wrap gap-3">
      <input className="control max-w-sm" aria-label="Tìm đơn hàng" placeholder="Mã đơn hoặc tên khách hàng..." value={query} onChange={e => setQuery(e.target.value)} />
      <select className="control max-w-48" aria-label="Trạng thái đơn hàng" value={status} onChange={e => { setStatus(e.target.value); setPage(1) }}><option value="">Tất cả trạng thái</option>{Object.entries(statuses).map(([key, label]) => <option key={key} value={key}>{label}</option>)}</select>
      <button type="button" className="btn" onClick={() => { setSearch(''); setQuery(''); setStatus(''); setPage(1); setRefresh(v => v + 1) }}>Làm mới</button>
    </form>{loading ? <p className="py-8 text-center" role="status">Đang tải đơn hàng...</p> : <div className="table-wrap"><table><thead><tr><th>Mã đơn</th><th>Khách hàng</th><th>Ngày đặt</th><th>Tổng tiền</th><th>Trạng thái</th><th>Thao tác</th></tr></thead><tbody>{data?.items.map(order => <tr key={order.id}><td className="font-medium">{order.orderCode}</td><td>{order.customerName}</td><td>{dateTime(order.createdAt)}</td><td>{money(order.finalTotal)}</td><td><Status value={order.status} /></td><td><button className="btn whitespace-nowrap" onClick={() => open(order)}>Xem chi tiết</button></td></tr>)}{!data?.items.length && <tr><td colSpan={6} className="py-8 text-center text-slate-500">Không tìm thấy đơn hàng.</td></tr>}</tbody></table></div>}
      <Pagination page={page} total={data?.total ?? 0} onChange={setPage} />
    </section>
  </>
}
