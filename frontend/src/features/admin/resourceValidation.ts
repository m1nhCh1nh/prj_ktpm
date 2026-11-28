import type { ResourceConfig } from './resourceConfig'

export function validateResource(config: ResourceConfig, resource: string, form: Record<string, string>, creating: boolean, now = new Date()) {
  const errors: Record<string, string> = {}
  for (const field of config.fields) {
    const value = (form[field.key] ?? '').trim()
    if ((field.required || (field.key === 'password' && creating)) && !value) { errors[field.key] = `Vui lòng nhập ${field.label.toLocaleLowerCase('vi')}.`; continue }
    if (!value) continue
    if (field.maxLength && value.length > field.maxLength) errors[field.key] = `Tối đa ${field.maxLength} ký tự.`
    if (field.type === 'number') {
      const number = Number(value)
      if (!Number.isFinite(number)) errors[field.key] = 'Vui lòng nhập một số hợp lệ.'
      else if (field.min !== undefined && number < field.min) errors[field.key] = `Giá trị tối thiểu là ${field.min.toLocaleString('vi-VN')}.`
      else if (field.max !== undefined && number > field.max) errors[field.key] = `Giá trị tối đa là ${field.max.toLocaleString('vi-VN')}.`
      else if ((field.key === 'stockQuantity' || field.key === 'usageLimit') && !Number.isInteger(number)) errors[field.key] = 'Vui lòng nhập số nguyên.'
      else if (Math.abs(number * 100 - Math.round(number * 100)) > .001) errors[field.key] = 'Chỉ nhập tối đa 2 chữ số thập phân.'
    }
    if (field.type === 'email' && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value)) errors[field.key] = 'Địa chỉ email không hợp lệ.'
    if (field.key === 'password' && value.length < 8) errors[field.key] = 'Mật khẩu cần ít nhất 8 ký tự.'
    if (field.options && !field.options.some(([option]) => option === value)) errors[field.key] = 'Vui lòng chọn một giá trị hợp lệ.'
    if (field.key === 'specsJson') {
      try { const data = JSON.parse(value); if (!data || typeof data !== 'object' || Array.isArray(data)) errors[field.key] = 'Thông số phải là một đối tượng JSON, ví dụ {"RAM":"16GB"}.' }
      catch { errors[field.key] = 'JSON chưa đúng cú pháp. Vui lòng kiểm tra dấu ngoặc và dấu phẩy.' }
    }
  }
  if (resource === 'products' && form.sku && !/^[A-Za-z0-9._-]+$/.test(form.sku.trim())) errors.sku = 'SKU chỉ gồm chữ, số, dấu chấm, gạch ngang hoặc gạch dưới.'
  if (resource === 'vouchers') {
    if (form.code && !/^[A-Za-z0-9_-]{2,50}$/.test(form.code.trim())) errors.code = 'Mã cần 2–50 ký tự: chữ, số, gạch ngang hoặc gạch dưới.'
    if (form.discountType === 'Percent' && Number(form.value) > 100) errors.value = 'Phần trăm giảm giá không được vượt quá 100%.'
    const expiry = Date.parse((form.expiryDate ?? '') + 'T23:59:59Z')
    if (!Number.isFinite(expiry) || expiry <= now.getTime()) errors.expiryDate = 'Ngày hết hạn phải ở hiện tại hoặc tương lai.'
  }
  return errors
}
