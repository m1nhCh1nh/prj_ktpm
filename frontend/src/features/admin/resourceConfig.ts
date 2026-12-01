export type Row = { id: number; [key: string]: string | number | boolean | null }
export type Field = { key: string; label: string; type?: 'text' | 'number' | 'email' | 'password' | 'select' | 'textarea' | 'date'; required?: boolean; options?: [string, string][]; source?: 'categories'; min?: number; max?: number; step?: string; default?: string; maxLength?: number }
export type ResourceConfig = { title: string; singular: string; endpoint: string; paginated?: boolean; deleteLabel: string; description: string; columns: { key: string; label: string; format?: 'money' | 'active' | 'type' | 'role' | 'date' }[]; fields: Field[] }
const active: Field = { key: 'isActive', label: 'Trạng thái', type: 'select', options: [['true', 'Hoạt động'], ['false', 'Ngừng hoạt động']], default: 'true' }
export const resourceConfigs: Record<string, ResourceConfig> = {
  products: { title: 'Sản phẩm', singular: 'sản phẩm', endpoint: 'products', paginated: true, deleteLabel: 'Ngừng bán', description: 'Thêm, sửa sản phẩm và cập nhật giá, tồn kho.', columns: [
    { key: 'name', label: 'Tên sản phẩm' }, { key: 'sku', label: 'SKU' }, { key: 'categoryName', label: 'Danh mục' }, { key: 'basePrice', label: 'Giá bán', format: 'money' }, { key: 'stockQuantity', label: 'Tồn kho' }, { key: 'isActive', label: 'Trạng thái', format: 'active' },
  ], fields: [
    { key: 'name', label: 'Tên sản phẩm', required: true, maxLength: 200 }, { key: 'sku', label: 'SKU', required: true, maxLength: 64 },
    { key: 'productType', label: 'Nhóm sản phẩm', type: 'select', options: [['Laptop', 'Laptop'], ['Phone', 'Điện thoại'], ['Component', 'Linh kiện']], default: 'Laptop' },
    { key: 'categoryId', label: 'Danh mục', type: 'select', source: 'categories', required: true },
    { key: 'basePrice', label: 'Giá bán (VND)', type: 'number', min: 0.01, max: 999999999999.99, step: '0.01', required: true },
    { key: 'stockQuantity', label: 'Số lượng tồn kho', type: 'number', min: 0, max: 2147483647, default: '0', required: true },
    { key: 'imageUrl', label: 'Ảnh sản phẩm', maxLength: 2000 }, active,
    { key: 'specsJson', label: 'Thông số kỹ thuật (JSON, không bắt buộc)', type: 'textarea', maxLength: 20000 },
  ] },
  categories: { title: 'Danh mục', singular: 'danh mục', endpoint: 'categories', deleteLabel: 'Xóa', description: 'Sắp xếp danh mục và danh mục con. Chuyển sản phẩm trước khi xóa danh mục.', columns: [
    { key: 'name', label: 'Tên danh mục' }, { key: 'parentName', label: 'Danh mục cha' }, { key: 'productCount', label: 'Sản phẩm' }, { key: 'childCount', label: 'Danh mục con' },
  ], fields: [{ key: 'name', label: 'Tên danh mục', required: true, maxLength: 100 }, { key: 'parentCategoryId', label: 'Danh mục cha', type: 'select', source: 'categories' }] },
  users: { title: 'Tài khoản', singular: 'tài khoản', endpoint: 'users', deleteLabel: 'Khóa', description: 'Tạo tài khoản, sửa thông tin, đổi quyền và khóa/mở khóa.', columns: [
    { key: 'fullName', label: 'Họ tên' }, { key: 'email', label: 'Email' }, { key: 'role', label: 'Vai trò', format: 'role' }, { key: 'isActive', label: 'Trạng thái', format: 'active' },
  ], fields: [
    { key: 'fullName', label: 'Họ và tên', required: true, maxLength: 120 }, { key: 'email', label: 'Email', type: 'email', required: true, maxLength: 256 },
    { key: 'role', label: 'Vai trò', type: 'select', options: [['Customer', 'Khách hàng'], ['Admin', 'Quản trị viên']], default: 'Customer' },
    { key: 'password', label: 'Mật khẩu (khi sửa: để trống để giữ nguyên)', type: 'password', maxLength: 128 }, active,
  ] },
  vouchers: { title: 'Voucher', singular: 'voucher', endpoint: 'vouchers', deleteLabel: 'Vô hiệu hóa', description: 'Quản lý mã giảm giá, điều kiện áp dụng và thời hạn.', columns: [
    { key: 'code', label: 'Mã giảm giá' }, { key: 'discountType', label: 'Loại giảm', format: 'type' }, { key: 'value', label: 'Giá trị' }, { key: 'minOrderValue', label: 'Đơn tối thiểu', format: 'money' }, { key: 'expiryDate', label: 'Hết hạn', format: 'date' }, { key: 'usedCount', label: 'Đã dùng' }, { key: 'usageLimit', label: 'Giới hạn' }, { key: 'isActive', label: 'Trạng thái', format: 'active' },
  ], fields: [
    { key: 'code', label: 'Mã voucher (chữ, số, dấu gạch)', required: true, maxLength: 50 },
    { key: 'discountType', label: 'Loại giảm giá', type: 'select', options: [['Percent', 'Phần trăm (%)'], ['Fixed', 'Số tiền (VND)']], default: 'Percent' },
    { key: 'value', label: 'Giá trị giảm', type: 'number', min: 0.01, max: 999999999999.99, step: '0.01', required: true },
    { key: 'minOrderValue', label: 'Giá trị đơn tối thiểu (VND)', type: 'number', min: 0, default: '0', required: true },
    { key: 'expiryDate', label: 'Ngày hết hạn (cuối ngày UTC)', type: 'date', required: true },
    { key: 'usageLimit', label: 'Giới hạn lượt sử dụng', type: 'number', min: 1, max: 2147483647, default: '100', required: true }, active,
  ] },
}
