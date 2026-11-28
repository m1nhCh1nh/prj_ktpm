export interface ApiResponse<T> {
  success: boolean
  data: T | null
  message: string | null
}

export interface Product {
  id: number
  name: string
  productType: string
  basePrice: number
  stockQuantity: number
  imageUrl: string | null
  specsJson?: string | null
  sku?: string | null
  categoryId?: number | null
}

export interface Category {
  id: number
  name: string
  children: Category[]
  products: Product[]
}

export interface User {
  id: number
  fullName: string
  email: string
  role: string
}

export interface AuthResponse {
  accessToken: string
  expiresAtUtc: string
  user: User
}
