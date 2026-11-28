import type { Metadata } from 'next'
import { AuthProvider } from '@/shared/AuthContext'
import '../index.css'

export const metadata: Metadata = {
  title: 'ElectroShop | Quản trị',
  description: 'Quản lý sản phẩm, đơn hàng và báo cáo ElectroShop.',
}

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return <html lang="vi"><body><AuthProvider>{children}</AuthProvider></body></html>
}
