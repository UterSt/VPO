import client from './client'
import type { CardRequest, CardResponse, CardReviewRequest } from '@/types'

export async function apiGetAllCards(): Promise<CardResponse[]> {
  const res = await client.get<CardResponse[]>('/api/v1/cards/all')
  return res.data
}

export async function apiGetDueCards(): Promise<CardResponse[]> {
  const res = await client.get<CardResponse[]>('/api/v1/cards/due')
  return res.data
}

export async function apiGetCard(id: string): Promise<CardResponse> {
  const res = await client.get<CardResponse>(`/api/v1/cards/${id}`)
  return res.data
}

export async function apiCreateCard(data: CardRequest): Promise<CardResponse> {
  const res = await client.post<CardResponse>('/api/v1/cards', data)
  return res.data
}

export async function apiUpdateCard(id: string, data: CardRequest): Promise<CardResponse> {
  const res = await client.put<CardResponse>(`/api/v1/cards/${id}`, data)
  return res.data
}

export async function apiDeleteCard(id: string): Promise<void> {
  await client.delete(`/api/v1/cards/${id}`)
}

export async function apiReviewCard(id: string, data: CardReviewRequest): Promise<CardResponse> {
  const res = await client.put<CardResponse>(`/api/v1/cards/review/${id}`, data)
  return res.data
}
