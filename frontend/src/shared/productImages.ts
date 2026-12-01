export function productImageUrl(value: string | null | undefined): string {
  if (!value) return '/images/product-placeholder.svg'
  if (/^https?:\/\/placehold\.co(?:\/|$)/i.test(value)) return '/images/product-placeholder.svg'
  if (value.startsWith('/media/')) {
    const origin = new URL(import.meta.env.VITE_API_URL ?? 'http://localhost:5247/api').origin
    return origin + value
  }
  return value
}
