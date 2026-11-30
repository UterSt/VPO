import { create } from 'zustand'
import i18n from '@/i18n'

type Theme = 'light' | 'dark'
type Lang = 'en' | 'ru'

interface SettingsState {
  theme: Theme
  language: Lang
  setTheme: (theme: Theme) => void
  setLanguage: (lang: Lang) => void
}

function applyTheme(theme: Theme) {
  if (theme === 'dark') {
    document.documentElement.classList.add('dark')
  } else {
    document.documentElement.classList.remove('dark')
  }
}

const savedTheme = (localStorage.getItem('wrd_theme') as Theme) || 'dark'
const savedLang = (localStorage.getItem('wrd_lang') as Lang) || 'ru'

applyTheme(savedTheme)

export const useSettingsStore = create<SettingsState>((set) => ({
  theme: savedTheme,
  language: savedLang,
  setTheme: (theme) => {
    localStorage.setItem('wrd_theme', theme)
    applyTheme(theme)
    set({ theme })
  },
  setLanguage: (language) => {
    localStorage.setItem('wrd_lang', language)
    i18n.changeLanguage(language)
    set({ language })
  },
}))
