import client from './client'
import { Language, type TranslationResponse } from '@/types'

export async function apiTranslate(
  word: string,
  originalLanguage: Language,
  targetLanguage: Language,
  context?: string
): Promise<TranslationResponse> {
  const params: Record<string, unknown> = { word, originalLanguage, targetLanguage }
  if (context) params.context = context
  const res = await client.get<TranslationResponse>('/api/v1/translation', { params })
  return res.data
}
