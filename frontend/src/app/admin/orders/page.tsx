import { Suspense } from 'react'
import { OrdersPage } from '@/features/admin/OrdersPage'
export default function Page() { return <Suspense fallback={<p>Đang tải...</p>}><OrdersPage /></Suspense> }
