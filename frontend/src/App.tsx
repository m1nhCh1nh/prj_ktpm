import { Navigate, Route, Routes } from 'react-router-dom'
import { AdminLayout } from '@/features/admin/AdminLayout'
import { DashboardPage } from '@/features/admin/DashboardPage'
import { OrdersPage as AdminOrdersPage } from '@/features/admin/OrdersPage'
import { ReportsPage } from '@/features/admin/ReportsPage'
import { ResourcePage } from '@/features/admin/ResourcePage'
import { AuthPage } from '@/features/catalog/AuthPage'
import { CatalogPage } from '@/features/catalog/CatalogPage'
import { ProductDetailPage } from '@/features/catalog/ProductDetailPage'
import { CartPage } from '@/features/checkout/CartPage'
import { CheckoutPage } from '@/features/checkout/CheckoutPage'
import { OrdersPage } from '@/features/orders/OrdersPage'
import { MainLayout } from '@/shared/MainLayout'

function BuildPcPlaceholder() {
  return <section className="mx-auto max-w-7xl px-4 py-20 text-center">
    <h1 className="text-3xl font-bold">Build PC</h1>
    <p className="mt-3 text-slate-500">Chức năng đang được phát triển bởi TV2.</p>
  </section>
}

export default function App() {
  return <Routes>
    <Route element={<MainLayout />}>
      <Route index element={<CatalogPage />} />
      <Route path="products/:id" element={<ProductDetailPage />} />
      <Route path="build-pc" element={<BuildPcPlaceholder />} />
      <Route path="cart" element={<CartPage />} />
      <Route path="checkout" element={<CheckoutPage />} />
      <Route path="orders" element={<OrdersPage />} />
    </Route>
    <Route path="login" element={<AuthPage />} />
    <Route path="admin" element={<AdminLayout />}>
      <Route index element={<DashboardPage />} />
      <Route path="products" element={<ResourcePage key="products" resource="products" />} />
      <Route path="categories" element={<ResourcePage key="categories" resource="categories" />} />
      <Route path="users" element={<ResourcePage key="users" resource="users" />} />
      <Route path="vouchers" element={<ResourcePage key="vouchers" resource="vouchers" />} />
      <Route path="orders" element={<AdminOrdersPage />} />
      <Route path="reports" element={<ReportsPage />} />
      <Route path="*" element={<Navigate to="/admin" replace />} />
    </Route>
    <Route path="*" element={<Navigate to="/" replace />} />
  </Routes>
}
