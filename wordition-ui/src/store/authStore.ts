import { create } from 'zustand'
import { parseJwt } from '@/lib/utils'
import type { JwtPayload } from '@/types'

interface AuthState {
  token: string | null
  user: { id: string; login: string; email?: string } | null
  setToken: (token: string | null) => void
  logout: () => void
}

function userFromToken(token: string) {
  try {
    const p = parseJwt(token) as JwtPayload
    return {
      id: p['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'],
      login: p['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name'],
      email: p['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress'],
    }
  } catch {
    return null
  }
}

const stored = localStorage.getItem('wrd_token')

export const useAuthStore = create<AuthState>((set) => ({
  token: stored,
  user: stored ? userFromToken(stored) : null,
  setToken: (token) => {
    if (token) {
      localStorage.setItem('wrd_token', token)
      set({ token, user: userFromToken(token) })
    } else {
      localStorage.removeItem('wrd_token')
      set({ token: null, user: null })
    }
  },
  logout: () => {
    localStorage.removeItem('wrd_token')
    set({ token: null, user: null })
  },
}))
