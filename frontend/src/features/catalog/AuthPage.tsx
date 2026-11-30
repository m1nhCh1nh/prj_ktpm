import axios from 'axios'
import { Zap, ShoppingBag, Package, ChartNoAxesCombined, ShieldCheck } from 'lucide-react'
import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { useAuth } from '@/shared/useAuth'

export function AuthPage() {
  const [searchParams] = useSearchParams(); const navigate = useNavigate(); const isRegister = searchParams.get('mode') === 'register'
  const [fullName, setFullName] = useState(''); const [email, setEmail] = useState(''); const [password, setPassword] = useState('')
  const [error, setError] = useState(''); const [submitting, setSubmitting] = useState(false); const { login, register } = useAuth()
  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); setError(''); setSubmitting(true)
    try {
      if (isRegister) await register(fullName, email, password)
      else await login(email, password)
      const destination = searchParams.get('next') ?? '/'
      navigate(destination.startsWith('/') && !destination.startsWith('//') && !destination.includes('\\') ? destination : '/', { replace: true })
    } catch (e) { setError(axios.isAxiosError(e) ? e.response?.data?.title ?? 'Không thể đăng nhập. Kiểm tra thông tin và kết nối API.' : e instanceof Error ? e.message : 'Đã xảy ra lỗi.') }
    finally { setSubmitting(false) }
  }
  return <main className="grid min-h-screen bg-white lg:grid-cols-[.9fr_1.1fr]">
    <aside className="relative hidden flex-col justify-between overflow-hidden bg-[#18181b] p-12 text-white lg:flex">
      <Link to="/" className="flex items-center gap-2.5 text-xl font-semibold tracking-tight"><span className="flex h-9 w-9 items-center justify-center rounded-lg bg-white text-zinc-900"><Zap size={20} fill="currentColor" /></span>ElectroShop.</Link>
      <div className="relative my-14 max-w-md"><span className="mb-7 inline-flex items-center gap-2 rounded-full border border-white/15 px-3 py-1.5 text-xs text-zinc-400"><ShieldCheck size={14} />Không gian quản lý ElectroShop</span><h1 className="text-4xl leading-[1.2] font-medium tracking-tight">Mọi hoạt động cửa hàng.<br /><span className="text-zinc-500">Trong một không gian.</span></h1><p className="mt-6 text-sm leading-7 text-zinc-400">Quản lý sản phẩm, theo dõi đơn hàng và nắm bắt hiệu quả kinh doanh một cách rõ ràng.</p>
        <div className="mt-9 grid grid-cols-3 gap-3">{([[Package, 'Sản phẩm'], [ShoppingBag, 'Đơn hàng'], [ChartNoAxesCombined, 'Báo cáo']] as const).map(([Icon, label]) => <div key={label} className="rounded-xl border border-white/10 bg-white/[.025] p-4"><Icon size={19} strokeWidth={1.3} className="mb-4 text-zinc-300" /><span className="text-xs text-zinc-400">{label}</span></div>)}</div>
      </div><p className="text-xs text-zinc-500">© {new Date().getFullYear()} ElectroShop · Cửa hàng công nghệ</p>
    </aside>
    <div className="flex flex-col justify-between px-6 py-8 sm:px-12"><Link to="/" className="self-end text-sm text-zinc-500 hover:text-zinc-900">Về cửa hàng</Link>
      <div className="mx-auto w-full max-w-[380px] py-12"><div className="mb-7 flex h-11 w-11 items-center justify-center rounded-xl bg-zinc-900 text-white lg:hidden"><Zap size={23} fill="currentColor" /></div>
        <h1 className="text-3xl font-semibold tracking-tight text-zinc-900">{isRegister ? 'Tạo tài khoản' : 'Chào mừng trở lại'}</h1><p className="mt-3 text-sm leading-6 text-zinc-500">{isRegister ? 'Đăng ký tài khoản để bắt đầu cùng ElectroShop.' : 'Đăng nhập tài khoản để tiếp tục với ElectroShop.'}</p>
        <form onSubmit={handleSubmit} className="mt-8 space-y-5">{isRegister && <Field label="Họ và tên" value={fullName} onChange={setFullName} autoComplete="name" required />}
          <Field label="Email" type="email" value={email} onChange={setEmail} autoComplete="email" required />
          <Field label="Mật khẩu" type="password" value={password} onChange={setPassword} autoComplete={isRegister ? 'new-password' : 'current-password'} minLength={isRegister ? 8 : undefined} required />
          {error && <p role="alert" className="rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700">{error}</p>}
          <button disabled={submitting} className="mt-1 w-full rounded-lg bg-zinc-900 px-4 py-3 text-sm font-medium text-white transition hover:bg-zinc-700 disabled:cursor-not-allowed disabled:opacity-60">{submitting ? 'Đang xử lý...' : isRegister ? 'Tạo tài khoản' : 'Đăng nhập'}</button>
        </form><p className="mt-7 text-center text-sm text-zinc-500">{isRegister ? 'Đã có tài khoản?' : 'Chưa có tài khoản?'} <Link to={isRegister ? '/login' : '/login?mode=register'} className="font-medium text-zinc-900 hover:underline">{isRegister ? 'Đăng nhập' : 'Đăng ký'}</Link></p>
        <div className="mt-9 flex items-center justify-center gap-2 border-t border-zinc-100 pt-6 text-xs text-zinc-400"><ShieldCheck size={14} />ElectroShop · Đồng hành cùng cửa hàng của bạn</div>
      </div><p className="text-center text-xs text-zinc-400">ElectroShop · Quản lý cửa hàng hiệu quả hơn</p>
    </div>
  </main>
}

function Field({ label, type = 'text', value, onChange, ...attributes }: {
  label: string; type?: string; value: string; onChange: (value: string) => void;
  autoComplete?: string; minLength?: number; required?: boolean;
}) {
  return <label className="block text-sm font-medium text-zinc-700">{label}<input {...attributes} type={type} value={value} onChange={e => onChange(e.target.value)} className="mt-2 w-full rounded-lg border border-zinc-200 bg-white px-3.5 py-3 text-base font-normal outline-none transition focus:border-zinc-400 focus:ring-2 focus:ring-zinc-100" /></label>
}
