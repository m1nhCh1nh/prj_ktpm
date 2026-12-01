import { Bell, X } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { useAuth } from '@/shared/useAuth'
import { ordersApi, orderError } from './ordersApi'
import { formatDate, statusLabels, type OrderNotification } from './orderTypes'

export function OrderNotificationBell({ refresh = 0 }: { refresh?: number }) {
  const { user } = useAuth()
  return user ? <NotificationPanel key={user.id} userId={user.id} refresh={refresh} /> : null
}

function NotificationPanel({ userId, refresh }: { userId: number; refresh: number }) {
  const key = 'electroshop.orderNotifications.read.' + userId
  const [read, setRead] = useState<number>(() => {
    try { return Number(localStorage.getItem(key)) || 0 } catch { return 0 }
  })
  const [entries, setEntries] = useState<OrderNotification[]>([])
  const [open, setOpen] = useState(false)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    const controller = new AbortController()
    const load = () => {
      ordersApi.notifications(controller.signal).then((items) => {
        if (!controller.signal.aborted) { setEntries(items); setError(''); setLoading(false) }
      }).catch((err: unknown) => {
        if (!controller.signal.aborted) { setError(orderError(err)); setLoading(false) }
      })
    }
    load()
    const interval = window.setInterval(load, 30000)
    return () => { controller.abort(); window.clearInterval(interval) }
  }, [refresh])

  const unread = entries.filter((entry) => entry.id > read).length
  const markRead = () => {
    const latest = Math.max(read, ...entries.map((entry) => entry.id))
    setRead(latest)
    try { localStorage.setItem(key, String(latest)) } catch { /* browser storage may be unavailable */ }
  }

  return (
    <div className="relative">
      <button type="button" aria-label={'Thông báo đơn hàng, ' + unread + ' chưa đọc'} aria-expanded={open}
        onClick={() => { setOpen(!open); if (!open) markRead() }}
        className="relative rounded-xl border border-slate-200 bg-white p-3 text-slate-700 hover:bg-blue-50">
        <Bell size={22} />
        {unread > 0 && <span className="absolute -right-1 -top-1 rounded-full bg-red-600 px-1.5 text-xs font-bold text-white">{unread}</span>}
      </button>
      {open && <section aria-label="Thông báo" className="absolute right-0 z-30 mt-2 w-72 max-w-[85vw] rounded-2xl border border-slate-200 bg-white shadow-xl sm:w-96">
        <div className="flex items-center justify-between border-b border-slate-100 p-4">
          <h2 className="font-bold">Thông báo đơn hàng</h2>
          <button aria-label="Đóng thông báo" onClick={() => setOpen(false)}><X size={18} /></button>
        </div>
        <div className="max-h-80 overflow-auto">
          {loading ? <p className="p-4 text-sm text-slate-500">Đang tải...</p> :
            error ? <p role="alert" className="p-4 text-sm text-red-700">{error}</p> :
            entries.length === 0 ? <p className="p-4 text-sm text-slate-500">Bạn chưa có thông báo.</p> :
            entries.map((entry) => <Link key={entry.id} to={'/orders?id=' + entry.orderId}
              onClick={() => { markRead(); setOpen(false) }}
              className="block border-b border-slate-100 px-4 py-3 hover:bg-slate-50">
              <p className="text-sm font-semibold text-blue-700">Đơn hàng {entry.orderCode}</p>
              <p className="mt-1 text-sm">{statusLabels[entry.status]}</p>
              <p className="text-xs text-slate-500">{formatDate(entry.changedAt)}</p>
            </Link>)}
        </div>
      </section>}
    </div>
  )
}
