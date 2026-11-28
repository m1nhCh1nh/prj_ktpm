import axios from 'axios'
import { ArrowLeft, Cpu } from 'lucide-react'
import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { useAuth } from '@/shared/useAuth'

export function AuthPage() {
  const [searchParams] = useSearchParams()
  const isRegister = searchParams.get('mode') === 'register'
  const [fullName, setFullName] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [submitting, setSubmitting] = useState(false)
  const { login, register } = useAuth()
  const navigate = useNavigate()

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    setError('')
    setSubmitting(true)
    try {
      if (isRegister) await register(fullName, email, password)
      else await login(email, password)
      navigate('/')
    } catch (requestError) {
      if (axios.isAxiosError(requestError)) {
        setError(requestError.response?.data?.title ?? 'Không thể xác thực. Vui lòng kiểm tra thông tin và thử lại.')
      } else {
        setError(requestError instanceof Error ? requestError.message : 'Đã xảy ra lỗi.')
      }
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div className="mx-auto grid min-h-[70vh] max-w-6xl items-center gap-12 px-4 py-12 md:grid-cols-2 sm:px-6">
      <div className="hidden rounded-3xl bg-slate-950 p-10 text-white md:block">
        <Link to="/" className="inline-flex items-center gap-2 text-lg font-black"><span className="rounded-xl bg-blue-600 p-2"><Cpu size={20} /></span> ElectroShop</Link>
        <h1 className="mt-14 text-4xl font-black leading-tight">Chào mừng bạn đến với thế giới công nghệ.</h1>
        <p className="mt-5 leading-7 text-slate-300">Đăng nhập để khám phá sản phẩm, quản lý đơn hàng và nhận hỗ trợ nhanh chóng.</p>
      </div>
      <div className="mx-auto w-full max-w-md">
        <Link to="/" className="inline-flex items-center gap-2 text-sm font-semibold text-slate-500 hover:text-blue-700"><ArrowLeft size={16} /> Về trang chủ</Link>
        <h1 className="mt-8 text-3xl font-black text-slate-900">{isRegister ? 'Tạo tài khoản' : 'Đăng nhập'}</h1>
        <p className="mt-2 text-sm text-slate-500">{isRegister ? 'Đăng ký để bắt đầu trải nghiệm ElectroShop.' : 'Nhập thông tin tài khoản của bạn.'}</p>
        <form onSubmit={handleSubmit} className="mt-7 space-y-4">
          {isRegister && <Field label="Họ và tên" value={fullName} onChange={setFullName} autoComplete="name" required />}
          <Field label="Email" type="email" value={email} onChange={setEmail} autoComplete="email" required />
          <Field label="Mật khẩu" type="password" value={password} onChange={setPassword} autoComplete={isRegister ? 'new-password' : 'current-password'} minLength={isRegister ? 8 : undefined} required />
          {error && <p role="alert" className="rounded-xl bg-red-50 p-3 text-sm text-red-700">{error}</p>}
          <button disabled={submitting} className="w-full rounded-xl bg-blue-700 px-4 py-3 font-bold text-white hover:bg-blue-800 disabled:cursor-not-allowed disabled:opacity-60">
            {submitting ? 'Đang xử lý...' : isRegister ? 'Đăng ký' : 'Đăng nhập'}
          </button>
        </form>
        <p className="mt-6 text-center text-sm text-slate-500">
          {isRegister ? 'Đã có tài khoản?' : 'Chưa có tài khoản?'}{' '}
          <Link to={isRegister ? '/login' : '/login?mode=register'} className="font-bold text-blue-700 hover:underline">{isRegister ? 'Đăng nhập' : 'Đăng ký ngay'}</Link>
        </p>
      </div>
    </div>
  )
}

function Field({
  label,
  type = 'text',
  value,
  onChange,
  ...attributes
}: {
  label: string
  type?: string
  value: string
  onChange: (value: string) => void
  autoComplete?: string
  minLength?: number
  required?: boolean
}) {
  return (
    <label className="block text-sm font-semibold text-slate-700">
      {label}
      <input {...attributes} type={type} value={value} onChange={(event) => onChange(event.target.value)} className="mt-2 w-full rounded-xl border border-slate-300 bg-white px-4 py-3 font-normal outline-none transition placeholder:text-slate-400 focus:border-blue-600 focus:ring-4 focus:ring-blue-100" />
    </label>
  )
}
