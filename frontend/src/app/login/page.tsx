import { Suspense } from 'react'
import { AuthPage } from '@/features/catalog/AuthPage'
export default function Page() {
  return <Suspense fallback={<p className="p-8">Đang tải...</p>}><AuthPage /></Suspense>
}
