import client from './client'
import type { AuthLoginRequest, AuthRegisterRequest } from '@/types'

export async function apiLogin(data: AuthLoginRequest): Promise<string> {
  const res = await client.post<string>('/api/v1/auth/login', data)
  return res.data
}

export async function apiRegister(data: AuthRegisterRequest): Promise<void> {
  await client.post('/api/v1/auth/register', data)
}

export async function apiRefresh(): Promise<string> {
  const res = await client.post<string>('/api/v1/auth/refresh')
  return res.data
}

export async function apiLogout(): Promise<void> {
  await client.post('/api/v1/auth/logout')
}
