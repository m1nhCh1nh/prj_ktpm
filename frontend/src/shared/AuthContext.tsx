import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { setCartUser } from '../features/checkout/cartStore'
import { apiClient } from './apiClient'
import { AuthContext } from './auth-context'
import type { ApiResponse, AuthResponse, User } from './types'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null)
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    let active = true
    async function restore() {
      if (!localStorage.getItem('accessToken')) {
        setCartUser(null)
        setLoading(false)
        return
      }
      try {
        const response = await apiClient.get<ApiResponse<User>>('/auth/me')
        if (!response.data.data) throw new Error('API không trả về thông tin người dùng.')
        if (active) {
          setCartUser(response.data.data.id)
          setUser(response.data.data)
        }
      } catch {
        if (active) {
          localStorage.removeItem('accessToken')
          localStorage.removeItem('user')
          setCartUser(null)
        }
      } finally {
        if (active) setLoading(false)
      }
    }
    void restore()
    const expired = () => {
      localStorage.removeItem('accessToken')
      localStorage.removeItem('user')
      setCartUser(null)
      setUser(null)
    }
    window.addEventListener('auth:expired', expired)
    return () => { active = false; window.removeEventListener('auth:expired', expired) }
  }, [])

  const storeSession = useCallback((session: AuthResponse) => {
    localStorage.setItem('accessToken', session.accessToken)
    localStorage.setItem('user', JSON.stringify(session.user))
    setCartUser(session.user.id)
    setUser(session.user)
  }, [])

  const login = useCallback(async (email: string, password: string) => {
    const response = await apiClient.post<ApiResponse<AuthResponse>>('/auth/login', { email, password })
    if (!response.data.data) throw new Error('API không trả về thông tin phiên đăng nhập.')
    storeSession(response.data.data)
  }, [storeSession])

  const register = useCallback(async (fullName: string, email: string, password: string) => {
    const response = await apiClient.post<ApiResponse<AuthResponse>>('/auth/register', {
      fullName,
      email,
      password,
    })
    if (!response.data.data) throw new Error('API không trả về thông tin phiên đăng ký.')
    storeSession(response.data.data)
  }, [storeSession])

  const logout = useCallback(() => {
    setCartUser(null)
    localStorage.removeItem('accessToken')
    localStorage.removeItem('user')
    setUser(null)
  }, [])

  const value = useMemo(
    () => ({ user, loading, isAuthenticated: user !== null, login, register, logout }),
    [user, loading, login, register, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
