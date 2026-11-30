import client from './client'
import type { TextDetailResponse, TextListResponse, TextRequest } from '@/types'

export async function apiGetAllTexts(): Promise<TextListResponse[]> {
  const res = await client.get<TextListResponse[]>('/api/v1/texts/all')
  return res.data
}

export async function apiGetText(id: string): Promise<TextDetailResponse> {
  const res = await client.get<TextDetailResponse>(`/api/v1/texts/${id}`)
  return res.data
}

export async function apiCreateText(data: TextRequest): Promise<TextListResponse> {
  const res = await client.post<TextListResponse>('/api/v1/texts', data)
  return res.data
}

export async function apiUpdateText(id: string, data: TextRequest): Promise<TextListResponse> {
  const res = await client.put<TextListResponse>(`/api/v1/texts/${id}`, data)
  return res.data
}

export async function apiDeleteText(id: string): Promise<void> {
  await client.delete(`/api/v1/texts/${id}`)
}
