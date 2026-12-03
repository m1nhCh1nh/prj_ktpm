import { useEffect, useRef, useState, type FormEvent } from 'react'
import { apiClient } from '@/shared/apiClient'
import { errorMessage, read } from './adminApi'
import { Notice, Pagination } from './components'
import { resourceConfigs, type Row } from './resourceConfig'
import { money } from './types'
import { Plus, Search, RotateCcw, PencilLine, Trash2, CirclePause, Save, X, Package, Upload, ImagePlus, CheckCircle2 } from 'lucide-react'
import { ProductImage } from '@/shared/ProductImage'
import { validateResource } from './resourceValidation'

export function ResourcePage({ resource }: { resource: string }) {
  const config = resourceConfigs[resource]
  const [rows, setRows] = useState<Row[]>([]); const [categories, setCategories] = useState<Row[]>([])
  const [total, setTotal] = useState(0); const [page, setPage] = useState(1)
  const [query, setQuery] = useState(''); const [search, setSearch] = useState(''); const [active, setActive] = useState('')
  const [categoryFilter, setCategoryFilter] = useState('')
  const [loading, setLoading] = useState(true); const [saving, setSaving] = useState(false)
  const [error, setError] = useState(''); const [success, setSuccess] = useState(''); const [refresh, setRefresh] = useState(0)
  const [editing, setEditing] = useState<number | 'new' | null>(null); const [form, setForm] = useState<Record<string, string>>({})
  const formRef = useRef<HTMLFormElement>(null)
  const [uploading, setUploading] = useState(false)
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({})
  function change(key: string, value: string) {
    setForm(previous => ({ ...previous, [key]: value }))
    setFieldErrors(previous => { const next = { ...previous }; delete next[key]; return next })
  }

  useEffect(() => {
    const controller = new AbortController(); setLoading(true); setError('')
    async function load() {
      const cats = await read<Row[]>('categories/manage', controller.signal)
      if (controller.signal.aborted) return
      setCategories(cats)
      if (config.paginated) {
        const params = new URLSearchParams({ page: String(page), pageSize: '10', q: search })
        if (active) params.set('isActive', active)
        if (categoryFilter) params.set('categoryId', categoryFilter)
        const result = await read<{ items: Row[]; total: number }>(config.endpoint + '?' + params, controller.signal)
        if (!controller.signal.aborted) { setRows(result.items); setTotal(result.total) }
      } else {
        const result = resource === 'categories' ? cats : await read<Row[]>(config.endpoint, controller.signal)
        const filtered = result.filter(row => Object.values(row).some(v => String(v ?? '').toLocaleLowerCase('vi').includes(search.toLocaleLowerCase('vi'))))
          .filter(row => !active || String(row.isActive) === active)
        if (!controller.signal.aborted) { setRows(filtered.slice((page - 1) * 10, page * 10)); setTotal(filtered.length) }
      }
    }
    void load().catch(e => { if (!controller.signal.aborted) setError(errorMessage(e)) })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [config, resource, page, search, active, categoryFilter, refresh])

  useEffect(() => {
    const timer = window.setTimeout(() => {
      const next = query.trim()
      if (next !== search) {
        setSearch(next)
        setPage(1)
      }
    }, 250)
    return () => window.clearTimeout(timer)
  }, [query, search])

  function open(row?: Row) {
    const next: Record<string, string> = {}
    for (const field of config.fields) {
      const value = row?.[field.key]
      next[field.key] = field.key === 'password' ? '' : field.type === 'date' && value ? String(value).slice(0, 10) : value != null ? String(value) : field.default ?? ''
    }
    setEditing(row?.id ?? 'new'); setForm(next); setError(''); setSuccess(''); setFieldErrors({})
    setTimeout(() => { formRef.current?.scrollIntoView({ behavior: 'smooth', block: 'start' }); formRef.current?.querySelector<HTMLInputElement>('input')?.focus() }, 0)
  }
  async function save(event: FormEvent) {
    event.preventDefault(); if (uploading) return
    const invalid = validateResource(config, resource, form, editing === 'new')
    setFieldErrors(invalid)
    if (Object.keys(invalid).length) { setError('Vui lòng kiểm tra những trường được đánh dấu bên dưới.'); return }
    setSaving(true); setError(''); setSuccess('')
    try {
      const payload: Record<string, unknown> = {}
      for (const field of config.fields) {
        const value = form[field.key]?.trim() ?? ''
        payload[field.key] = field.key === 'isActive' ? value === 'true' : field.type === 'number' || field.key === 'categoryId' || field.key === 'parentCategoryId'
          ? value === '' ? null : Number(value) : field.type === 'date' ? value + 'T23:59:59Z' : value || null
      }
      if (resource === 'users' && editing === 'new' && !payload.password) throw new Error('Nhập mật khẩu tối thiểu 8 ký tự.')
      if (resource === 'vouchers' && payload.discountType === 'Percent' && Number(payload.value) > 100) throw new Error('Phần trăm giảm giá phải từ 0 đến 100.')
      if (payload.specsJson) { try { JSON.parse(String(payload.specsJson)) } catch { throw new Error('Thông số kỹ thuật phải là JSON hợp lệ.') } }
      if (editing === 'new') await apiClient.post('/admin/' + config.endpoint, payload)
      else await apiClient.put(`/admin/${config.endpoint}/${editing}`, payload)
      setEditing(null); setSuccess('Đã lưu ' + config.singular + '.'); setPage(1); setRefresh(v => v + 1)
    } catch (e) {
      const message = errorMessage(e); setError(message)
      if (/SKU/i.test(message)) setFieldErrors({ sku: message })
      else if (/email/i.test(message)) setFieldErrors({ email: message })
      else if (/voucher đã tồn tại/i.test(message)) setFieldErrors({ code: message })
    } finally { setSaving(false) }
  }
  async function upload(file?: File) {
    if (!file) return
    const invalid = !['image/jpeg', 'image/png', 'image/webp'].includes(file.type) ? 'Chỉ chọn file JPG, PNG hoặc WebP.' : file.size > 6 * 1024 * 1024 ? 'Ảnh vượt quá 6 MB. Vui lòng chọn ảnh nhỏ hơn.' : file.size === 0 ? 'File ảnh đang trống.' : ''
    if (invalid) { setFieldErrors(previous => ({ ...previous, imageUrl: invalid })); return }
    setUploading(true); setError(''); setSuccess('')
    try {
      const body = new FormData(); body.append('file', file)
      const response = await apiClient.post('/admin/assets/products', body, { headers: { 'Content-Type': 'multipart/form-data' } })
      change('imageUrl', response.data.data.imageUrl)
    } catch (e) { setFieldErrors(previous => ({ ...previous, imageUrl: errorMessage(e) })) }
    finally { setUploading(false) }
  }
  async function remove(row: Row) {
    if (!window.confirm(`${config.deleteLabel} ${config.singular} "${row.name ?? row.fullName ?? row.code}"?`)) return
    setSaving(true); setError(''); setSuccess('')
    try {
      await apiClient.delete(`/admin/${config.endpoint}/${row.id}`)
      setSuccess('Đã ' + config.deleteLabel.toLocaleLowerCase('vi') + ' ' + config.singular + '.')
      setEditing(null); setPage(1); setRefresh(v => v + 1)
    } catch (e) { setError(errorMessage(e)) } finally { setSaving(false) }
  }
  function cell(row: Row, key: string, format?: string) {
    const value = row[key]
    if (key === 'name' && resource === 'products') return <div className="flex min-w-64 items-center gap-3"><span className="flex h-16 w-16 shrink-0 items-center justify-center overflow-hidden rounded-lg border border-zinc-200 bg-white">{typeof row.imageUrl === 'string' && row.imageUrl ? <ProductImage src={row.imageUrl} alt={String(value)} className="h-full w-full object-contain p-1.5" /> : <Package size={22} className="text-zinc-400" />}</span><span className="line-clamp-3 max-w-64 text-sm font-medium leading-5 text-zinc-800">{String(value)}</span></div>
    if (key === 'fullName') return <div className="flex items-center gap-3"><span className="avatar">{String(value).split(' ').map(v => v[0]).slice(-2).join('')}</span><span className="whitespace-nowrap font-medium">{String(value)}</span></div>
    if (key === 'code') return <span className="whitespace-nowrap rounded-md bg-zinc-100 px-2 py-1 font-mono text-xs font-medium">{String(value)}</span>
    if (key === 'sku') return <span className="whitespace-nowrap font-mono text-xs text-zinc-500">{String(value)}</span>
    if (key === 'parentName') return categories.find(c => c.id === row.parentCategoryId)?.name ?? 'Danh mục gốc'
    if (format === 'money') return money(Number(value))
    if (format === 'active') return <span className={`inline-flex items-center gap-1.5 whitespace-nowrap rounded-full border px-2.5 py-1 text-xs font-medium ${value ? 'border-emerald-200/60 bg-emerald-50 text-emerald-700' : 'border-zinc-200 bg-zinc-50 text-zinc-500'}`}><span className="h-1.5 w-1.5 rounded-full bg-current" />{value ? 'Hoạt động' : 'Đã tắt'}</span>
    if (format === 'type') return value === 'Percent' ? 'Phần trăm' : 'Số tiền'
    if (format === 'role') return value === 'Admin' ? 'Quản trị viên' : 'Khách hàng'
    if (format === 'date') return String(value).slice(0, 10).split('-').reverse().join('/')
    return String(value ?? '—')
  }
  return <><div className="mb-7 flex flex-wrap items-start justify-between gap-4"><div><h1>{config.title}</h1><p className="text-sm text-zinc-500">{config.description}</p></div><button className="btn btn-primary" disabled={saving || uploading} onClick={() => open()}><Plus size={16} />Thêm {config.singular}</button></div>
    <Notice error={error} success={success} />
    {resource === 'products' && <p className="mb-5 text-xs leading-5 text-zinc-500">Ảnh tải mới được lưu trên Cloudinary; ảnh local cũ vẫn cần máy chủ API chứa file. Tồn kho lấy theo dữ liệu công khai; số lượng 0 cần được kiểm tra và cập nhật trước khi bán.</p>}
    {editing !== null && <form ref={formRef} onSubmit={save} noValidate className="panel mb-6 scroll-mt-5" aria-label={`Form ${config.singular}`}>
      <div className="mb-6 flex items-start justify-between border-b border-zinc-100 pb-5"><div><h2>{editing === 'new' ? 'Thêm' : 'Sửa'} {config.singular}</h2><p className="mt-1 text-sm text-zinc-400">Điền thông tin bên dưới. Các trường có * là bắt buộc.</p></div><button type="button" className="icon-btn" aria-label="Đóng form" onClick={() => setEditing(null)} disabled={saving || uploading}><X size={18} /></button></div>
      <fieldset disabled={saving || uploading} className="grid gap-5 sm:grid-cols-2">{config.fields.map(field => {
        const options = field.source === 'categories' ? categories.filter(c => c.id !== editing).map(c => [String(c.id), String(c.name)] as [string, string]) : field.options
        if (field.key === 'imageUrl') return <div className="sm:col-span-2" key={field.key}>
          <p className="mb-2 text-sm font-medium text-zinc-700">Ảnh sản phẩm</p>
          <div className={`flex flex-wrap items-center gap-5 rounded-xl border border-dashed p-5 ${fieldErrors.imageUrl ? 'border-red-300 bg-red-50/30' : 'border-orange-200 bg-orange-50/30'}`}>
            <div className="flex h-28 w-28 items-center justify-center overflow-hidden rounded-lg border border-zinc-200 bg-white">{form.imageUrl ? <ProductImage src={form.imageUrl} alt="Xem trước ảnh sản phẩm" className="h-full w-full object-contain p-2" /> : <ImagePlus size={30} strokeWidth={1.3} className="text-zinc-300" />}</div>
            <div><label className="btn cursor-pointer bg-white"><Upload size={16} />{uploading ? 'Đang tải ảnh lên...' : form.imageUrl ? 'Chọn ảnh khác từ máy' : 'Tải ảnh từ máy'}<input type="file" className="sr-only" accept="image/jpeg,image/png,image/webp" aria-label="Chọn file ảnh sản phẩm" disabled={uploading || saving} onChange={e => { const file = e.target.files?.[0]; e.target.value = ''; void upload(file) }} /></label>
              <p className="mt-2 text-xs leading-5 text-zinc-500">JPG, PNG hoặc WebP · Tối đa 6 MB.<br />Ảnh được tối ưu WebP rồi tải lên Cloudinary.</p>
              {form.imageUrl && <div className="mt-2 flex items-center gap-3"><span className="inline-flex items-center gap-1 text-xs text-emerald-700"><CheckCircle2 size={13} />Đã có ảnh</span><button type="button" className="text-xs text-red-600 hover:underline" onClick={() => change('imageUrl', '')}>Bỏ ảnh</button></div>}
            </div>
          </div>{fieldErrors.imageUrl && <p role="alert" className="mt-2 text-sm text-red-600">{fieldErrors.imageUrl}</p>}
        </div>
        return <label className={`field ${field.type === 'textarea' ? 'sm:col-span-2' : ''}`} key={field.key}>{field.label}{field.required && ' *'}
          {field.type === 'select' ? <select value={form[field.key]} aria-invalid={!!fieldErrors[field.key]} onChange={e => change(field.key, e.target.value)} required={field.required}>
            {field.source === 'categories' && <option value="">{field.required ? 'Chọn danh mục' : 'Danh mục gốc'}</option>}
            {options?.map(([value, label]) => <option key={value} value={value}>{label}</option>)}
          </select> : field.type === 'textarea' ? <textarea value={form[field.key]} rows={3} aria-invalid={!!fieldErrors[field.key]} maxLength={field.maxLength} onChange={e => change(field.key, e.target.value)} /> :
            <input type={field.type ?? 'text'} value={form[field.key]} aria-invalid={!!fieldErrors[field.key]} onChange={e => change(field.key, e.target.value)} required={field.required || (field.key === 'password' && editing === 'new')} min={field.min} max={field.max} step={field.step ?? (field.type === 'number' ? '1' : undefined)} maxLength={field.maxLength} minLength={field.key === 'password' ? 8 : undefined} autoComplete={field.type === 'password' ? 'new-password' : undefined} />}
          {resource === 'products' && field.key === 'productType' && <span className="text-xs font-normal text-zinc-500">VGA/CPU/RAM là danh mục linh kiện, không phải nhóm sản phẩm riêng. Để Build PC nhận diện, chọn “Linh kiện” ở đây rồi chọn danh mục cụ thể bên dưới.</span>}
          {fieldErrors[field.key] && <span role="alert" className="text-xs font-normal text-red-600">{fieldErrors[field.key]}</span>}
        </label>
      })}</fieldset>
      <div className="mt-6 flex justify-end gap-3 border-t border-zinc-100 pt-5"><button type="button" className="btn" disabled={saving || uploading} onClick={() => setEditing(null)}>Hủy</button><button className="btn btn-primary" disabled={saving || uploading}><Save size={15} />{saving ? 'Đang lưu...' : uploading ? 'Đang tải ảnh...' : 'Lưu thay đổi'}</button></div>
    </form>}
    <section className="panel"><form onSubmit={e => e.preventDefault()} className="mb-5 flex flex-wrap gap-3">
      <div className="relative w-full max-w-sm"><Search size={16} className="pointer-events-none absolute left-3 top-3 text-zinc-400" /><input aria-label={`Tìm ${config.singular}`} className="control pl-9!" placeholder={`Tìm ${config.singular}...`} value={query} onChange={e => setQuery(e.target.value)} /></div>
      {resource !== 'categories' && <select className="control max-w-48" aria-label="Lọc trạng thái" value={active} onChange={e => { setActive(e.target.value); setPage(1) }}><option value="">Mọi trạng thái</option><option value="true">Hoạt động</option><option value="false">Ngừng hoạt động</option></select>}
      {resource === 'products' && <select className="control max-w-52" aria-label="Lọc danh mục sản phẩm" value={categoryFilter} onChange={e => { setCategoryFilter(e.target.value); setPage(1) }}><option value="">Tất cả danh mục</option>{categories.map(c => <option key={c.id} value={c.id}>{String(c.name)}</option>)}</select>}
      <button type="button" className="btn" onClick={() => { setSearch(''); setQuery(''); setActive(''); setCategoryFilter(''); setPage(1); setRefresh(v => v + 1) }}><RotateCcw size={14} />Làm mới</button>
    </form>
      {loading ? <p className="py-8 text-center" role="status">Đang tải dữ liệu...</p> : <div className="table-wrap"><table><thead><tr>{config.columns.map(c => <th key={c.key}>{c.label}</th>)}<th>Thao tác</th></tr></thead><tbody>{rows.map(row => <tr key={row.id}>
        {config.columns.map(c => <td key={c.key} className="max-w-72 break-words">{cell(row, c.key, c.format)}</td>)}
        <td><div className="flex gap-2"><button className="btn btn-small" disabled={saving} onClick={() => open(row)}><PencilLine size={13} />Sửa</button><button className="btn btn-small btn-danger whitespace-nowrap" disabled={saving || (resource !== 'categories' && row.isActive === false)} onClick={() => void remove(row)}>{resource === 'categories' ? <Trash2 size={13} /> : <CirclePause size={13} />}{config.deleteLabel}</button></div></td>
      </tr>)}{!rows.length && <tr><td colSpan={config.columns.length + 1} className="py-8 text-center text-slate-500">Không có dữ liệu phù hợp.</td></tr>}</tbody></table></div>}
      <Pagination page={page} total={total} onChange={setPage} />
    </section>
  </>
}
