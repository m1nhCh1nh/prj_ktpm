import { formatVnd } from './format'
import type { CheckoutQuote } from './types'

export function OrderSummary({ quote, loading }: { quote: CheckoutQuote; loading?: boolean }) {
  return <dl className={`space-y-3 text-sm transition-opacity ${loading ? 'opacity-50' : ''}`} aria-busy={loading}>
    <Row label="Tạm tính" value={formatVnd(quote.subTotal)} />
    {quote.discount > 0 && <Row label={`Giảm giá${quote.voucher?.applied ? ` (${quote.voucher.code})` : ''}`} value={`− ${formatVnd(quote.discount)}`} tone="text-emerald-700" />}
    <Row label={`VAT (${Math.round(quote.vatRate * 100)}%)`} value={formatVnd(quote.vat)} />
    <Row label={`Phí vận chuyển · ${quote.shippingLabel}`} value={quote.freeShipping ? 'Miễn phí' : formatVnd(quote.shippingFee)} tone={quote.freeShipping ? 'text-emerald-700' : undefined} />
    <div className="flex items-baseline justify-between border-t border-slate-200 pt-4">
      <dt className="font-semibold text-slate-900">Tổng cộng</dt>
      <dd className="text-2xl font-bold tracking-tight text-orange-600">{formatVnd(quote.finalTotal)}</dd>
    </div>
  </dl>
}

function Row({ label, value, tone }: { label: string; value: string; tone?: string }) {
  return <div className="flex justify-between gap-4"><dt className="text-slate-500">{label}</dt><dd className={`font-medium ${tone ?? 'text-slate-800'}`}>{value}</dd></div>
}
