'use client'

import { useEffect, useState } from 'react'
import { errorMessage, previewCheckout, syncCartLines, type CheckoutSelection } from './checkoutApi'
import type { CheckoutQuote, QuoteLine } from './types'

/**
 * Lấy giá từ máy chủ cho giỏ hàng. Đã đăng nhập: gọi /checkout/preview (đủ voucher, VAT, ship).
 * Khách chưa đăng nhập: chỉ đồng bộ giá + tồn kho qua /checkout/cart-lines.
 */
export function useCheckoutPricing(selection: CheckoutSelection, authenticated: boolean) {
  const [quote, setQuote] = useState<CheckoutQuote | null>(null)
  const [lines, setLines] = useState<QuoteLine[] | null>(null)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState('')
  const [refreshToken, setRefreshToken] = useState(0)

  const key = JSON.stringify([
    authenticated, selection.voucherCode, selection.shippingMethod,
    selection.items.map(i => [i.productId, i.quantity, i.addonSurcharge, i.addonServicesSummary]),
  ])

  useEffect(() => {
    if (selection.items.length === 0) { setQuote(null); setLines([]); setLoading(false); setError(''); return }
    const controller = new AbortController()
    setLoading(true); setError('')
    const timer = setTimeout(() => {
      const request = authenticated
        ? previewCheckout(selection, controller.signal).then(result => { setQuote(result); setLines(result.lines) })
        : syncCartLines(selection.items, controller.signal).then(result => { setQuote(null); setLines(result) })
      request
        .catch(reason => { const message = errorMessage(reason); if (message) setError(message) })
        .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    }, 350)
    return () => { clearTimeout(timer); controller.abort() }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [key, refreshToken])

  return { quote, lines, loading, error, refresh: () => setRefreshToken(token => token + 1) }
}
