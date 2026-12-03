import { useSyncExternalStore } from 'react'
import type { CartItem, Recipient } from './types'

// Giỏ hàng lưu ở localStorage dưới dạng "external store" nên không cần Provider bọc layout:
// bất kỳ component nào (kể cả của TV1/TV2) đều dùng được useCart()/addToCart().

const STORAGE_KEY = 'electroshop.cart.v1'
const USER_STORAGE_PREFIX = `${STORAGE_KEY}.user.`
const MAX_LINES = 50
const MAX_QUANTITY = 99

interface CartState {
  items: CartItem[]
  voucherCode: string
  shippingMethod: string
  paymentMethod: string
  recipient: Recipient
}

export const EMPTY_RECIPIENT: Recipient = { fullName: '', phone: '', province: '', district: '', ward: '', addressLine: '', note: null }

const EMPTY: CartState = { items: [], voucherCode: '', shippingMethod: 'Standard', paymentMethod: 'VietQr', recipient: EMPTY_RECIPIENT }

function getInitialUserId(): number | null {
  if (typeof window === 'undefined') return null
  try {
    if (!localStorage.getItem('accessToken')) return null
    const user = JSON.parse(localStorage.getItem('user') ?? 'null') as { id?: unknown } | null
    return typeof user?.id === 'number' && Number.isInteger(user.id) && user.id > 0 ? user.id : null
  } catch {
    return null
  }
}

let activeUserId: number | null = getInitialUserId()
let state: CartState = EMPTY
let loadedKey: string | null = null
const listeners = new Set<() => void>()

const num = (value: unknown, fallback = 0) => (typeof value === 'number' && Number.isFinite(value) ? value : fallback)
const text = (value: unknown) => (typeof value === 'string' ? value : null)

function sanitizeRecipient(raw: unknown): Recipient {
  if (!raw || typeof raw !== 'object') return EMPTY_RECIPIENT
  const source = raw as Record<string, unknown>
  const field = (key: string, max: number) => (text(source[key]) ?? '').slice(0, max)
  return {
    fullName: field('fullName', 100), phone: field('phone', 20), province: field('province', 100),
    district: field('district', 100), ward: field('ward', 100), addressLine: field('addressLine', 200),
    note: text(source.note)?.slice(0, 300) ?? null,
  }
}

function sanitize(raw: unknown): CartState {
  if (!raw || typeof raw !== 'object') return EMPTY
  const source = raw as Record<string, unknown>
  const items = (Array.isArray(source.items) ? source.items : []).flatMap((entry): CartItem[] => {
    if (!entry || typeof entry !== 'object') return []
    const item = entry as Record<string, unknown>
    const productId = Math.trunc(num(item.productId))
    if (productId <= 0) return []
    const addon = text(item.addonServicesSummary)
    return [{
      productId,
      name: text(item.name) ?? `Sản phẩm #${productId}`,
      imageUrl: text(item.imageUrl),
      unitPrice: Math.max(num(item.unitPrice), 0),
      quantity: Math.min(Math.max(Math.trunc(num(item.quantity, 1)), 1), MAX_QUANTITY),
      stockQuantity: Math.max(Math.trunc(num(item.stockQuantity)), 0),
      addonSurcharge: addon ? Math.max(num(item.addonSurcharge), 0) : 0,
      addonServicesSummary: addon,
    }]
  }).slice(0, MAX_LINES)
  return {
    items,
    voucherCode: text(source.voucherCode)?.slice(0, 50) ?? '',
    shippingMethod: text(source.shippingMethod) ?? EMPTY.shippingMethod,
    paymentMethod: text(source.paymentMethod) ?? EMPTY.paymentMethod,
    recipient: sanitizeRecipient(source.recipient),
  }
}

function load() {
  if (typeof window === 'undefined') return
  const key = activeUserId === null ? STORAGE_KEY : `${USER_STORAGE_PREFIX}${activeUserId}`
  if (loadedKey === key) return
  try {
    let stored = localStorage.getItem(key)
    if (!stored && activeUserId !== null) {
      stored = localStorage.getItem(STORAGE_KEY)
      if (stored) {
        localStorage.setItem(key, stored)
        localStorage.removeItem(STORAGE_KEY)
      }
    }
    state = stored ? sanitize(JSON.parse(stored)) : EMPTY
  } catch {
    state = EMPTY
  }
  loadedKey = key
}

function commit(next: CartState) {
  load()
  state = next
  const key = activeUserId === null ? STORAGE_KEY : `${USER_STORAGE_PREFIX}${activeUserId}`
  try { localStorage.setItem(key, JSON.stringify(next)) } catch { /* Trình duyệt chặn lưu trữ: giỏ chỉ sống trong phiên. */ }
  listeners.forEach(listener => listener())
}

function subscribe(listener: () => void) {
  load()
  listeners.add(listener)
  const onStorage = (event: StorageEvent) => {
    const key = activeUserId === null ? STORAGE_KEY : `${USER_STORAGE_PREFIX}${activeUserId}`
    if (event.key !== key) return
    try { state = event.newValue ? sanitize(JSON.parse(event.newValue)) : EMPTY } catch { state = EMPTY }
    listeners.forEach(notify => notify())
  }
  window.addEventListener('storage', onStorage)
  return () => { listeners.delete(listener); window.removeEventListener('storage', onStorage) }
}

const getSnapshot = () => { load(); return state }
const getServerSnapshot = () => EMPTY

export function setCartUser(userId: number | null) {
  load()
  const nextUserId = typeof userId === 'number' && Number.isInteger(userId) && userId > 0 ? userId : null
  if (activeUserId === nextUserId) return
  activeUserId = nextUserId
  loadedKey = null
  load()
  listeners.forEach(listener => listener())
}

/** Khóa dòng giỏ: cùng sản phẩm nhưng khác gói dịch vụ là hai dòng khác nhau. */
export const lineKey = (item: Pick<CartItem, 'productId' | 'addonServicesSummary'>) =>
  `${item.productId}|${item.addonServicesSummary ?? ''}`

export interface AddToCartInput {
  id: number
  name: string
  imageUrl: string | null
  basePrice: number
  stockQuantity: number
}

/** TV1 gọi từ trang chi tiết; TV2 truyền thêm `addon` (phụ phí + mô tả gói dịch vụ Decorator). */
export function addToCart(product: AddToCartInput, quantity = 1, addon?: { surcharge: number; summary: string }) {
  load()
  const summary = addon?.summary.trim() || null
  const surcharge = summary ? Math.max(addon?.surcharge ?? 0, 0) : 0
  const candidate: CartItem = {
    productId: product.id, name: product.name, imageUrl: product.imageUrl,
    unitPrice: product.basePrice + surcharge, quantity: Math.min(Math.max(Math.trunc(quantity), 1), MAX_QUANTITY),
    stockQuantity: product.stockQuantity, addonSurcharge: surcharge, addonServicesSummary: summary,
  }
  const existing = state.items.findIndex(item => lineKey(item) === lineKey(candidate))
  if (existing >= 0) {
    const items = state.items.map((item, index) => index === existing
      ? { ...item, ...candidate, quantity: Math.min(item.quantity + candidate.quantity, MAX_QUANTITY) } : item)
    commit({ ...state, items })
  } else if (state.items.length < MAX_LINES) {
    commit({ ...state, items: [...state.items, candidate] })
  }
}

export function addBatchToCart(products: readonly AddToCartInput[]): boolean {
  load()
  if (products.length === 0) return false

  const items = [...state.items]
  for (const product of products) {
    const candidate: CartItem = {
      productId: product.id,
      name: product.name,
      imageUrl: product.imageUrl,
      unitPrice: product.basePrice,
      quantity: 1,
      stockQuantity: product.stockQuantity,
      addonSurcharge: 0,
      addonServicesSummary: null,
    }
    const existing = items.findIndex(item => lineKey(item) === lineKey(candidate))
    if (existing >= 0) {
      items[existing] = {
        ...items[existing],
        ...candidate,
        quantity: Math.min(items[existing].quantity + candidate.quantity, MAX_QUANTITY),
      }
    } else {
      if (items.length >= MAX_LINES) return false
      items.push(candidate)
    }
  }

  commit({ ...state, items })
  return true
}

export function setQuantity(key: string, quantity: number) {
  load()
  const bounded = Math.min(Math.max(Math.trunc(quantity), 1), MAX_QUANTITY)
  commit({ ...state, items: state.items.map(item => lineKey(item) === key ? { ...item, quantity: bounded } : item) })
}

export function removeItem(key: string) {
  load()
  commit({ ...state, items: state.items.filter(item => lineKey(item) !== key) })
}

export function clearCart() { load(); commit({ ...state, items: [], voucherCode: '' }) }
export function setVoucherCode(code: string) { load(); commit({ ...state, voucherCode: code.trim().toUpperCase().slice(0, 50) }) }
export function setShippingMethod(code: string) { load(); commit({ ...state, shippingMethod: code }) }
export function setPaymentMethod(method: string) { load(); commit({ ...state, paymentMethod: method }) }
export function setRecipient(recipient: Recipient) { load(); commit({ ...state, recipient }) }

export function useCart() {
  const snapshot = useSyncExternalStore(subscribe, getSnapshot, getServerSnapshot)
  return { ...snapshot, count: snapshot.items.reduce((sum, item) => sum + item.quantity, 0) }
}
