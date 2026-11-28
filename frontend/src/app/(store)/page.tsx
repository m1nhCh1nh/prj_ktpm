import { Suspense } from 'react'
import { CatalogPage } from '@/features/catalog/CatalogPage'
export default function Page() {
  return <Suspense fallback={<p className="p-8">Đang tải...</p>}><CatalogPage /></Suspense>
}
