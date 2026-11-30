export function formatInterval(minutes: number, lang: 'en' | 'ru'): string {
  if (minutes < 60) {
    return lang === 'ru' ? `${minutes}м` : `${minutes}m`
  }
  const hours = Math.round(minutes / 60)
  if (hours < 24) {
    return lang === 'ru' ? `${hours}ч` : `${hours}h`
  }
  const days = Math.round(minutes / 1440)
  return lang === 'ru' ? `${days}д` : `${days}d`
}

export function formatDuration(ms: number, lang: 'en' | 'ru'): string {
  const totalSeconds = Math.floor(ms / 1000)
  const minutes = Math.floor(totalSeconds / 60)
  const seconds = totalSeconds % 60
  if (minutes === 0) {
    return lang === 'ru' ? `${seconds}с` : `${seconds}s`
  }
  return lang === 'ru'
    ? `${minutes}м ${seconds}с`
    : `${minutes}m ${seconds}s`
}

export function formatDate(dateStr: string, lang: 'en' | 'ru'): string {
  const date = new Date(dateStr)
  return date.toLocaleDateString(lang === 'ru' ? 'ru-RU' : 'en-US', {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
  })
}

export function isDue(dueStr: string): boolean {
  return new Date(dueStr) <= new Date()
}
