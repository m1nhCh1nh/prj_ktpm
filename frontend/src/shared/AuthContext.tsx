'use client'

import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { apiClient } from './apiClient'
import { AuthContext } from './auth-context'
import type { ApiResponse, AuthResponse, User } from './types'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null)
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    let active = true
    async function restore() {
      if (!localStorage.getItem('accessToken')) { setLoading(false); return }
      try {
        const response = await apiClient.get<ApiResponse<User>>('/auth/me')
        if (active) setUser(response.data.data)
      } catch {
        if (active) localStorage.removeItem('accessToken')
      } finally {
        if (active) setLoading(false)
      }
    }
    void restore()
    const expired = () => { localStorage.removeItem('accessToken'); setUser(null) }
    window.addEventListener('auth:expired', expired)
    return () => { active = false; window.removeEventListener('auth:expired', expired) }
  }, [])

  const storeSession = useCallback((session: AuthResponse) => {
    localStorage.setItem('accessToken', session.accessToken)
    localStorage.setItem('user', JSON.stringify(session.user))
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
