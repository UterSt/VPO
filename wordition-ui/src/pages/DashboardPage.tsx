import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { CreditCard, BookOpen, Zap, ArrowRight, Loader2 } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/badge-skeleton'
import { apiGetAllCards, apiGetDueCards } from '@/api/cards'
import { apiGetAllTexts } from '@/api/texts'
import { useAuthStore } from '@/store/authStore'

function StatCard({
  label,
  value,
  icon: Icon,
  accent,
  loading,
}: {
  label: string
  value: number
  icon: React.ComponentType<{ className?: string }>
  accent: string
  loading: boolean
}) {
  return (
    <div className="bg-card rounded-xl border border-border p-5 flex items-center gap-4">
      <div className={`w-11 h-11 rounded-xl flex items-center justify-center ${accent}`}>
        <Icon className="w-5 h-5" />
      </div>
      <div className="min-w-0">
        {loading ? (
          <Skeleton className="h-7 w-12 mb-1" />
        ) : (
          <p className="text-2xl font-bold text-foreground">{value}</p>
        )}
        <p className="text-xs text-muted-foreground truncate">{label}</p>
      </div>
    </div>
  )
}

export function DashboardPage() {
  const { t } = useTranslation()
  const user = useAuthStore((s) => s.user)

  const { data: allCards, isLoading: loadingAll } = useQuery({
    queryKey: ['cards', 'all'],
    queryFn: apiGetAllCards,
  })

  const { data: dueCards, isLoading: loadingDue } = useQuery({
    queryKey: ['cards', 'due'],
    queryFn: apiGetDueCards,
  })

  const { data: texts, isLoading: loadingTexts } = useQuery({
    queryKey: ['texts'],
    queryFn: apiGetAllTexts,
  })

  const dueCount = dueCards?.length ?? 0
  const totalCards = allCards?.length ?? 0
  const totalTexts = texts?.length ?? 0

  return (
    <div className="max-w-2xl mx-auto px-4 md:px-8 py-8 animate-fade-in">
      <div className="mb-8">
        <h1 className="text-2xl font-bold text-foreground">
          {t('dashboard.greeting')}, {user?.login} 👋
        </h1>
        <p className="text-muted-foreground mt-1 text-sm">{t('dashboard.title')}</p>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-3 gap-3 mb-8">
        <StatCard
          label={t('dashboard.dueCards')}
          value={dueCount}
          icon={Zap}
          accent="bg-primary/10 text-primary"
          loading={loadingDue}
        />
        <StatCard
          label={t('dashboard.totalCards')}
          value={totalCards}
          icon={CreditCard}
          accent="bg-secondary/10 text-secondary"
          loading={loadingAll}
        />
        <StatCard
          label={t('dashboard.totalTexts')}
          value={totalTexts}
          icon={BookOpen}
          accent="bg-emerald-500/10 text-emerald-500"
          loading={loadingTexts}
        />
      </div>

      {loadingDue ? (
        <Skeleton className="h-24 w-full rounded-xl" />
      ) : dueCount > 0 ? (
        <div className="bg-gradient-to-br from-primary/10 via-primary/5 to-secondary/10 border border-primary/20 rounded-xl p-6 flex flex-col sm:flex-row items-start sm:items-center justify-between gap-4">
          <div>
            <div className="flex items-center gap-2 mb-1">
              <Zap className="w-4 h-4 text-primary" />
              <span className="text-sm font-semibold text-primary">
                {dueCount} {t('dashboard.dueCards')}
              </span>
            </div>
            <p className="text-foreground font-medium">
              {t('review.noDueHint').replace('All', "You've got work to do!")}
            </p>
          </div>
          <Button asChild size="lg" className="shrink-0 gap-2">
            <Link to="/cards/review">
              {t('dashboard.startReview')}
              <ArrowRight className="w-4 h-4" />
            </Link>
          </Button>
        </div>
      ) : totalCards === 0 ? (
        <div className="bg-card border border-border rounded-xl p-8 text-center">
          <CreditCard className="w-10 h-10 text-muted-foreground mx-auto mb-3" />
          <p className="font-medium text-foreground mb-1">{t('dashboard.noCards')}</p>
          <p className="text-sm text-muted-foreground mb-4">{t('dashboard.addFirst')}</p>
          <Button asChild variant="outline" size="sm">
            <Link to="/cards/new">{t('cards.addCard')}</Link>
          </Button>
        </div>
      ) : (
        <div className="bg-card border border-border rounded-xl p-6 flex items-center gap-4">
          <div className="w-10 h-10 rounded-full bg-emerald-500/10 flex items-center justify-center shrink-0">
            <span className="text-xl">🎉</span>
          </div>
          <div>
            <p className="font-semibold text-foreground">{t('dashboard.allCaughtUp')}</p>
            <p className="text-sm text-muted-foreground mt-0.5">{t('review.noDueHint')}</p>
          </div>
        </div>
      )}

      {(loadingAll || loadingDue) && (
        <div className="flex items-center gap-2 text-muted-foreground text-sm mt-4">
          <Loader2 className="w-3 h-3 animate-spin" />
          {t('common.loading')}
        </div>
      )}
    </div>
  )
}
