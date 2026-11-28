import { Navigate, Route, Routes } from 'react-router-dom'
import { AuthPage } from '@/features/catalog/AuthPage'
import { CatalogPage } from '@/features/catalog/CatalogPage'
import { ProductDetailPage } from '@/features/catalog/ProductDetailPage'
import { MainLayout } from '@/shared/MainLayout'

function FeaturePlaceholder({ title }: { title: string }) {
  return (
    <section className="mx-auto max-w-7xl px-4 py-20 text-center sm:px-6">
      <p className="text-sm font-bold uppercase tracking-widest text-blue-700">Đang phát triển</p>
      <h1 className="mt-3 text-3xl font-black text-slate-900">{title}</h1>
      <p className="mt-3 text-slate-500">Feature folder và API contract đã sẵn sàng cho thành viên phụ trách.</p>
    </section>
  )
}

function App() {
  return (
    <Routes>
      <Route element={<MainLayout />}>
        <Route index element={<CatalogPage />} />
        <Route path="products/:id" element={<ProductDetailPage />} />
        <Route path="build-pc" element={<FeaturePlaceholder title="Build PC" />} />
        <Route path="checkout" element={<FeaturePlaceholder title="Giỏ hàng & thanh toán" />} />
        <Route path="orders" element={<FeaturePlaceholder title="Đơn hàng của tôi" />} />
        <Route path="admin/*" element={<FeaturePlaceholder title="Khu vực quản trị" />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Route>
      <Route path="/login" element={<AuthPage />} />
    </Routes>
  )
}

export default App
