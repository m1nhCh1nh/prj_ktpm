export function productImageUrl(value: string | null | undefined): string {
  if (!value) return '/images/product-placeholder.svg'
  if (value.startsWith('/media/')) {
    const origin = new URL(process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5247/api').origin
    return origin + value
  }
  return value
}
