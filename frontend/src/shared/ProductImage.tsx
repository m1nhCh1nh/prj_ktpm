'use client'

import type { ImgHTMLAttributes } from 'react'
import { productImageUrl } from './productImages'

export function ProductImage({ src, alt, ...props }: Omit<ImgHTMLAttributes<HTMLImageElement>, 'src'> & { src?: string | null }) {
  return <img {...props} src={productImageUrl(src)} alt={alt ?? ''} loading={props.loading ?? 'lazy'} onError={event => {
    if (!event.currentTarget.src.endsWith('/images/product-placeholder.svg')) event.currentTarget.src = '/images/product-placeholder.svg'
  }} />
}
