import { useCallback, useMemo, useState, type ReactNode } from 'react'
import { apiClient } from './apiClient'
import { AuthContext } from './auth-context'
import type { ApiResponse, AuthResponse, User } from './types'

function readStoredUser(): User | null {
  const savedUser = localStorage.getItem('user')
  if (!savedUser) return null

  try {
    return JSON.parse(savedUser) as User
  } catch {
    localStorage.removeItem('user')
    localStorage.removeItem('accessToken')
    return null
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(readStoredUser)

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
    () => ({ user, isAuthenticated: user !== null, login, register, logout }),
    [user, login, register, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
