import axios from 'axios'

const apiBaseUrl = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5247/api'

export const apiClient = axios.create({
  baseURL: apiBaseUrl,
  headers: { 'Content-Type': 'application/json' },
})

apiClient.interceptors.request.use((config) => {
  const token = typeof window !== 'undefined' ? localStorage.getItem('accessToken') : null
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

apiClient.interceptors.response.use(response => response, error => {
  if (error.response?.status === 401 && typeof window !== 'undefined')
    window.dispatchEvent(new Event('auth:expired'))
  return Promise.reject(error)
})
