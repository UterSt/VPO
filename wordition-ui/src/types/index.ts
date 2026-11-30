export enum Language {
  Russian = 0,
  English = 1,
}

export enum Rating {
  Again = 1,
  Hard = 2,
  Good = 3,
  Easy = 4,
}

export enum CardState {
  New = 0,
  Learning = 1,
  Review = 2,
  Relearning = 3,
}

export enum WordTokenType {
  Word = 'Word',
  Number = 'Number',
  Space = 'Space',
  Point = 'Point',
}

export interface LengthRepetitionIntervals {
  again: number
  hard: number
  good: number
  easy: number
}

export interface CardResponse {
  id: string
  word: string
  contextSentence?: string
  translation: string
  definition?: string
  language: Language
  due: string
  createdAt: string
  intervals: LengthRepetitionIntervals
  state: CardState
  lastReviewedAt: string | null
}

export interface CardRequest {
  word: string
  contextSentence?: string
  translation: string
  definition?: string
  sourceLanguage: Language
  translationLanguage: Language
}

export interface CardReviewRequest {
  rating: Rating
  reviewDuration: number
}

export interface TextListResponse {
  id: string
  title: string
  language: Language
  isPublic: boolean
  createdAt: string
}

export interface TextDetailResponse {
  id: string
  title: string
  language: Language
  isPublic: boolean
  createdAt: string
  tokens: Token[]
}

export interface TextRequest {
  title: string
  text: string
  isPublic: boolean
  language: Language
}

export interface Token {
  content: string
  type: WordTokenType
  position: number
}

export interface TranslationResponse {
  translation: string
  definition?: string
  wordType?: string
}

export interface AuthLoginRequest {
  login: string
  password: string
}

export interface AuthRegisterRequest {
  login: string
  password: string
  email: { value: string }
}

export interface JwtPayload {
  'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier': string
  'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name': string
  'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress'?: string
  exp: number
}
