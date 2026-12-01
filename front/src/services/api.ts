import type { AuthResponse, UserInfo } from '../types/api'

let accessToken: string | null = null
export const setAccessToken = (value: string | null) => { accessToken = value }

async function request<T>(path: string, init: RequestInit = {}, retry = true): Promise<T> {
  const headers = new Headers(init.headers)
  if (!(init.body instanceof FormData)) headers.set('Content-Type', 'application/json')
  if (accessToken) headers.set('Authorization', `Bearer ${accessToken}`)
  const response = await fetch(path, { ...init, headers, credentials: 'include' })
  if (response.status === 401 && retry && !path.endsWith('/auth/refresh')) {
    const refreshed = await fetch('/api/v1/auth/refresh', { method: 'POST', headers: { 'Content-Type': 'application/json' }, credentials: 'include', body: '{}' })
    if (refreshed.ok) { const auth = await refreshed.json() as AuthResponse; setAccessToken(auth.accessToken); return request<T>(path, init, false) }
  }
  if (!response.ok) { const problem = await response.json().catch(() => null); const validation=problem?.errors?Object.values(problem.errors).flat().join(' '):null; throw new Error(validation||problem?.detail||problem?.title||`HTTP ${response.status}`) }
  if (response.status === 204) return undefined as T
  return response.json() as Promise<T>
}

export const api = {
  get: <T>(path: string) => request<T>(path),
  post: <T>(path: string, body?: unknown) => request<T>(path, { method: 'POST', body: JSON.stringify(body ?? {}) }),
  put: <T>(path: string, body: unknown) => request<T>(path, { method: 'PUT', body: JSON.stringify(body) }),
  login: (userName: string, password: string) => request<AuthResponse>('/api/v1/auth/login', { method: 'POST', body: JSON.stringify({ userName, password }) }, false),
  restoreSession: async () => { const response=await fetch('/api/v1/auth/session',{method:'POST',credentials:'include'}); if(response.status===204)return null; if(!response.ok)return null; const auth=await response.json() as AuthResponse; setAccessToken(auth.accessToken); return request<UserInfo>('/api/v1/auth/me',{},false) },
  register: (body: { firstName:string; lastName:string; email:string; password:string; phone?:string; branchId:string }) => request<{message:string}>('/api/v1/auth/register', { method: 'POST', body: JSON.stringify(body) }, false),
  me: () => request<UserInfo>('/api/v1/auth/me'),
  logout: () => request<void>('/api/v1/auth/logout', { method: 'POST', body: '{}' })
}
