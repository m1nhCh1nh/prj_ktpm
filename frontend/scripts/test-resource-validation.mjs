import fs from 'node:fs'
import vm from 'node:vm'
import assert from 'node:assert/strict'
import ts from 'typescript'

function load(file) {
  const source = fs.readFileSync(new URL(file, import.meta.url), 'utf8')
  const js = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS, target: ts.ScriptTarget.ES2022 } }).outputText
  const context = { exports: {} }; vm.runInNewContext(js, context)
  return context.exports
}
const { resourceConfigs } = load('../src/features/admin/resourceConfig.ts')
const { validateResource } = load('../src/features/admin/resourceValidation.ts')
const product = { name: 'CPU Intel Core i5', sku: 'XV-12345', productType: 'Component', categoryId: '1', basePrice: '4590000', stockQuantity: '0', specsJson: '{}', imageUrl: '/media/uploads/test.jpg', isActive: 'true' }
const validate = (resource, form, creating = true) => validateResource(resourceConfigs[resource], resource, form, creating, new Date('2026-11-28T00:00:00Z'))
assert.equal(Object.keys(validate('products', product)).length, 0)
assert.ok(validate('products', { ...product, name: ' ' }).name)
assert.ok(validate('products', { ...product, basePrice: '-1' }).basePrice)
assert.ok(validate('products', { ...product, basePrice: '1.123' }).basePrice)
assert.ok(validate('products', { ...product, stockQuantity: '1.2' }).stockQuantity)
assert.ok(validate('products', { ...product, stockQuantity: '-1' }).stockQuantity)
assert.ok(validate('products', { ...product, categoryId: '' }).categoryId)
assert.ok(validate('products', { ...product, sku: 'A B' }).sku)
assert.ok(validate('products', { ...product, specsJson: '{' }).specsJson)
assert.ok(validate('products', { ...product, specsJson: '[]' }).specsJson)
const user = { fullName: 'Test User', email: 'test@example.test', role: 'Customer', password: 'Testing123!', isActive: 'true' }
assert.equal(Object.keys(validate('users', user)).length, 0)
assert.ok(validate('users', { ...user, email: 'bad' }).email)
assert.ok(validate('users', { ...user, password: '' }).password)
assert.equal(Object.keys(validate('users', { ...user, password: '' }, false)).length, 0)
const voucher = { code: 'WELCOME10', discountType: 'Percent', value: '10', minOrderValue: '0', expiryDate: '2027-01-01', usageLimit: '10', isActive: 'true' }
assert.equal(Object.keys(validate('vouchers', voucher)).length, 0)
assert.ok(validate('vouchers', { ...voucher, value: '101' }).value)
assert.ok(validate('vouchers', { ...voucher, expiryDate: '2020-01-01' }).expiryDate)
assert.ok(validate('vouchers', { ...voucher, code: 'x' }).code)
console.log('PASS: 18 frontend resource validation assertions (products, users, vouchers).')
