import { notFound } from 'next/navigation'
const names: Record<string, string> = { 'build-pc': 'Build PC', checkout: 'Giỏ hàng và thanh toán', orders: 'Đơn hàng của tôi' }
export default async function Page({ params }: { params: Promise<{ feature: string }> }) {
  const { feature } = await params
  if (!names[feature]) notFound()
  return <section className="mx-auto max-w-4xl px-5 py-16"><h1 className="text-3xl font-bold">{names[feature]}</h1><p className="mt-4 text-slate-500">Phân hệ đang chờ thành viên phụ trách tích hợp.</p></section>
}
