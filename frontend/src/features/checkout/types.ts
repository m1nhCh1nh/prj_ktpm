export interface CartItem {
  productId: number
  name: string
  imageUrl: string | null
  /** Giá hiển thị tạm (snapshot lúc thêm); giá thật luôn do máy chủ tính lại. */
  unitPrice: number
  quantity: number
  stockQuantity: number
  addonSurcharge: number
  addonServicesSummary: string | null
}

export interface QuoteLine {
  productId: number
  name: string
  imageUrl: string | null
  quantity: number
  unitPrice: number
  basePrice: number
  addonSurcharge: number
  addonServicesSummary: string | null
  lineTotal: number
  stockQuantity: number
  isAvailable: boolean
  warning: string | null
}

export interface VoucherQuote {
  code: string
  applied: boolean
  message: string | null
  discountType: string | null
  value: number | null
  discountAmount: number
}

export interface CheckoutQuote {
  lines: QuoteLine[]
  subTotal: number
  discount: number
  taxableAmount: number
  vatRate: number
  vat: number
  shippingMethod: string
  shippingLabel: string
  estimatedDelivery: string
  shippingFee: number
  freeShipping: boolean
  finalTotal: number
  voucher: VoucherQuote | null
  warnings: string[]
  canPlaceOrder: boolean
}

export interface PaymentInstruction {
  method: string
  kind: 'QrImage' | 'Simulated'
  status: 'AwaitingPayment' | 'Failed'
  isSimulated: boolean
  reference: string
  amount: number
  message: string
  qrImageUrl: string | null
  bank: { bankName: string; accountNo: string; accountName: string } | null
  transferNote: string | null
  expiresAtUtc: string | null
}

export interface Recipient {
  fullName: string
  phone: string
  province: string
  district: string
  ward: string
  addressLine: string
  note: string | null
}

export interface PlaceOrderResult {
  orderId: number
  quote: CheckoutQuote
  payment: PaymentInstruction
  recipient: Recipient
}

export interface ShippingOption {
  code: string
  label: string
  estimatedDelivery: string
  fee: number
  freeShippingThreshold: number | null
}

export interface PaymentOption {
  method: string
  label: string
  description: string
  isSimulated: boolean
}

export interface CheckoutOptions {
  shipping: ShippingOption[]
  payment: PaymentOption[]
  vatRate: number
}
