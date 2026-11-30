import { useTranslation } from 'react-i18next'
import { Sun, Moon, Languages, User } from 'lucide-react'
import { Switch } from '@/components/ui/switch-tabs'
import { Badge } from '@/components/ui/badge-skeleton'
import { useSettingsStore } from '@/store/settingsStore'
import { useAuthStore } from '@/store/authStore'

function Section({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <div className="bg-card border border-border rounded-xl overflow-hidden">
      <div className="px-5 py-3 border-b border-border bg-muted/30">
        <p className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">
          {title}
        </p>
      </div>
      <div className="divide-y divide-border">{children}</div>
    </div>
  )
}

function Row({
  label,
  description,
  children,
}: {
  label: string
  description?: string
  children: React.ReactNode
}) {
  return (
    <div className="flex items-center justify-between gap-4 px-5 py-4">
      <div className="min-w-0">
        <p className="text-sm font-medium text-foreground">{label}</p>
        {description && <p className="text-xs text-muted-foreground mt-0.5">{description}</p>}
      </div>
      {children}
    </div>
  )
}

export function SettingsPage() {
  const { t } = useTranslation()
  const { theme, setTheme, language, setLanguage } = useSettingsStore()
  const user = useAuthStore((s) => s.user)

  return (
    <div className="max-w-lg mx-auto px-4 md:px-8 py-8">
      <h1 className="text-2xl font-bold text-foreground mb-8">{t('settings.title')}</h1>

      <div className="flex flex-col gap-4">
        <Section title={t('settings.appearance')}>
          <Row
            label={t('settings.theme')}
            description={theme === 'dark' ? t('settings.themeDark') : t('settings.themeLight')}
          >
            <div className="flex items-center gap-2">
              <Sun className="w-4 h-4 text-muted-foreground" />
              <Switch
                checked={theme === 'dark'}
                onCheckedChange={(v) => setTheme(v ? 'dark' : 'light')}
              />
              <Moon className="w-4 h-4 text-muted-foreground" />
            </div>
          </Row>

          <Row
            label={t('settings.interfaceLang')}
            description={language === 'ru' ? 'Русский' : 'English'}
          >
            <div className="flex items-center gap-2">
              <Languages className="w-4 h-4 text-muted-foreground" />
              <div className="flex gap-1.5">
                <button
                  onClick={() => setLanguage('ru')}
                  className={`px-2.5 py-1 rounded-md text-xs font-semibold transition-all ${
                    language === 'ru'
                      ? 'bg-primary text-primary-foreground'
                      : 'bg-muted text-muted-foreground hover:text-foreground'
                  }`}
                >
                  RU
                </button>
                <button
                  onClick={() => setLanguage('en')}
                  className={`px-2.5 py-1 rounded-md text-xs font-semibold transition-all ${
                    language === 'en'
                      ? 'bg-primary text-primary-foreground'
                      : 'bg-muted text-muted-foreground hover:text-foreground'
                  }`}
                >
                  EN
                </button>
              </div>
            </div>
          </Row>
        </Section>

        <Section title={t('settings.profile')}>
          <Row label={t('settings.username')}>
            <div className="flex items-center gap-2">
              <User className="w-3.5 h-3.5 text-muted-foreground" />
              <span className="text-sm text-foreground font-medium">{user?.login}</span>
            </div>
          </Row>
          <Row label={t('settings.email')}>
            <span className="text-sm text-muted-foreground">
              {user?.email ?? t('settings.notSpecified')}
            </span>
          </Row>
          <Row label="ID">
            <Badge variant="muted" className="font-mono text-xs">
              {user?.id?.slice(0, 8)}…
            </Badge>
          </Row>
        </Section>
      </div>
    </div>
  )
}
