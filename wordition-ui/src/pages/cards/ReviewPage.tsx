import { useState, useEffect, useCallback } from 'react'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useMutation } from '@tanstack/react-query'
import { ArrowLeft, Trophy, Clock, CreditCard } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { apiGetDueCards, apiReviewCard } from '@/api/cards'
import { Rating, CardState, type CardResponse } from '@/types'
import { formatInterval, formatDuration } from '@/lib/format'
import { useSettingsStore } from '@/store/settingsStore'
import { toast } from 'sonner'

const RATING_CONFIG = [
  {
    rating: Rating.Again,
    labelKey: 'review.again',
    cls: 'border-destructive/40 text-destructive hover:bg-destructive hover:text-destructive-foreground',
  },
  {
    rating: Rating.Hard,
    labelKey: 'review.hard',
    cls: 'border-amber-500/40 text-amber-500 hover:bg-amber-500 hover:text-white',
  },
  {
    rating: Rating.Good,
    labelKey: 'review.good',
    cls: 'border-emerald-500/40 text-emerald-500 hover:bg-emerald-500 hover:text-white',
  },
  {
    rating: Rating.Easy,
    labelKey: 'review.easy',
    cls: 'border-primary/40 text-primary hover:bg-primary hover:text-primary-foreground',
  },
]

function getIntervalMins(card: CardResponse, rating: Rating): number {
  return {
    [Rating.Again]: card.intervals.again,
    [Rating.Hard]: card.intervals.hard,
    [Rating.Good]: card.intervals.good,
    [Rating.Easy]: card.intervals.easy,
  }[rating]
}

// РЎРѕСЂС‚РёСЂРѕРІРєР°: СЃРЅР°С‡Р°Р»Р° РєР°СЂС‚РѕС‡РєРё Сѓ РєРѕС‚РѕСЂС‹С… Due СѓР¶Рµ РЅР°СЃС‚СѓРїРёР» (РїРѕ Due asc),
// РїРѕС‚РѕРј Р±СѓРґСѓС‰РёРµ (С‚РѕР¶Рµ РїРѕ Due asc вЂ” Р±Р»РёР¶Р°Р№С€РёРµ РїРµСЂРІС‹РјРё)
function sortQueue(cards: CardResponse[]): CardResponse[] {
  const now = new Date()
  const due = cards.filter((c) => new Date(c.due) <= now).sort(
    (a, b) => new Date(a.due).getTime() - new Date(b.due).getTime()
  )
  const future = cards.filter((c) => new Date(c.due) > now).sort(
    (a, b) => new Date(a.due).getTime() - new Date(b.due).getTime()
  )
  return [...due, ...future]
}

// РЎС‡С‘С‚С‡РёРєРё РїРѕ С‚РёРїСѓ РєР°СЂС‚РѕС‡РµРє РІ РѕС‡РµСЂРµРґРё
interface QueueCounts {
  new: number
  learning: number
  review: number
}

function getCounts(queue: CardResponse[]): QueueCounts {
  return {
    new: queue.filter((c) => c.lastReviewedAt === null).length,
    learning: queue.filter(
      (c) => c.lastReviewedAt !== null &&
        (c.state === CardState.Learning || c.state === CardState.Relearning)
    ).length,
    review: queue.filter((c) => c.state === CardState.Review).length,
  }
}

function QueueCounters({ counts }: { counts: QueueCounts }) {
  return (
    <div className="flex items-center gap-4 text-lg font-bold">
      <span className="text-sky-400">{counts.new}</span>
      <span className="text-rose-500">{counts.learning}</span>
      <span className="text-emerald-500">{counts.review}</span>
    </div>
  )
}

function ReviewCard({
  card,
  counts,
  onReviewed,
}: {
  card: CardResponse
  counts: QueueCounts
  onReviewed: (updatedCard: CardResponse) => void
}) {
  const { t } = useTranslation()
  const { language } = useSettingsStore()
  const [flipped, setFlipped] = useState(false)
  const [startedAt] = useState(() => Date.now())

  const reviewMutation = useMutation({
    mutationFn: (rating: Rating) =>
      apiReviewCard(card.id, {
        rating,
        reviewDuration: Date.now() - startedAt,
      }),
    onSuccess: (updatedCard) => onReviewed(updatedCard),
    onError: () => toast.error(t('common.error')),
  })

  return (
    <div className="flex flex-col items-center w-full max-w-md mx-auto">
      {/* РЎС‡С‘С‚С‡РёРєРё РІ СЃС‚РёР»Рµ Anki */}
      <div className="flex items-center justify-between w-full mb-6">
        <QueueCounters counts={counts} />
      </div>

      <div className="flip-card-container w-full" style={{ height: 300 }}>
        <div className={`flip-card-inner${flipped ? ' flipped' : ''}`}>
          {/* Р›РёС†РµРІР°СЏ СЃС‚РѕСЂРѕРЅР° вЂ” С‚РѕР»СЊРєРѕ СЃР»РѕРІРѕ */}
          <div
            className={`flip-card-front bg-card border-2 rounded-2xl p-8 flex flex-col items-center justify-center gap-3 transition-all ${
              !flipped
                ? 'border-primary/30 cursor-pointer hover:border-primary/50'
                : 'border-border'
            }`}
            onClick={() => !flipped && setFlipped(true)}
          >
            <p className="text-3xl font-bold text-foreground text-center">{card.word}</p>
            {!flipped && (
              <p className="text-xs text-muted-foreground/50 mt-4">{t('review.tapToFlip')}</p>
            )}
          </div>

          {/* РћР±РѕСЂРѕС‚РЅР°СЏ СЃС‚РѕСЂРѕРЅР° вЂ” СЃР»РѕРІРѕ + РїРµСЂРµРІРѕРґ + РѕРїСЂРµРґРµР»РµРЅРёРµ + РєРѕРЅС‚РµРєСЃС‚ */}
          <div className="flip-card-back bg-card border-2 border-primary/30 rounded-2xl p-8 flex flex-col items-center justify-center gap-2">
            <p className="text-lg font-semibold text-muted-foreground text-center">{card.word}</p>
            <div className="w-8 h-px bg-border my-1" />
            <p className="text-2xl font-bold text-foreground text-center">{card.translation}</p>
            {card.definition && (
              <p className="text-sm text-muted-foreground text-center mt-1">{card.definition}</p>
            )}
            {card.contextSentence && (
              <p className="text-xs text-muted-foreground/60 text-center italic px-4 mt-1">
                &ldquo;{card.contextSentence}&rdquo;
              </p>
            )}
          </div>
        </div>
      </div>

      <div className="mt-6 w-full flex flex-col gap-3">
        {!flipped ? (
          <Button size="lg" className="w-full" onClick={() => setFlipped(true)}>
            {t('review.tapToFlip')}
          </Button>
        ) : (
          <div className="grid grid-cols-4 gap-2">
            {RATING_CONFIG.map(({ rating, labelKey, cls }) => (
              <button
                key={rating}
                onClick={() => reviewMutation.mutate(rating)}
                disabled={reviewMutation.isPending}
                className={`flex flex-col items-center gap-1.5 border rounded-xl py-3 px-2 text-xs font-semibold transition-all duration-150 ${cls} disabled:opacity-50`}
              >
                <span>{t(labelKey)}</span>
                <span className="font-normal text-[10px] opacity-70">
                  {formatInterval(getIntervalMins(card, rating), language)}
                </span>
              </button>
            ))}
          </div>
        )}
      </div>
    </div>
  )
}

function SessionComplete({ count, durationMs }: { count: number; durationMs: number }) {
  const { t } = useTranslation()
  const { language } = useSettingsStore()

  return (
    <div className="flex flex-col items-center text-center animate-slide-up max-w-sm mx-auto py-8">
      <div className="w-20 h-20 rounded-full bg-primary/10 flex items-center justify-center mb-6">
        <Trophy className="w-9 h-9 text-primary" />
      </div>
      <h2 className="text-2xl font-bold text-foreground mb-2">{t('review.doneTitle')}</h2>
      <p className="text-muted-foreground mb-8">{t('review.doneSubtitle')}</p>

      <div className="flex gap-8 mb-8">
        <div className="flex flex-col items-center gap-1">
          <div className="flex items-center gap-1.5 text-3xl font-bold text-foreground">
            <CreditCard className="w-6 h-6 text-primary" />
            {count}
          </div>
          <span className="text-xs text-muted-foreground">{t('review.cardsReviewed')}</span>
        </div>
        <div className="w-px bg-border" />
        <div className="flex flex-col items-center gap-1">
          <div className="flex items-center gap-1.5 text-3xl font-bold text-foreground">
            <Clock className="w-6 h-6 text-secondary" />
            {formatDuration(durationMs, language)}
          </div>
          <span className="text-xs text-muted-foreground">{t('review.totalTime')}</span>
        </div>
      </div>

      <Button asChild size="lg">
        <Link to="/">{t('review.backToDash')}</Link>
      </Button>
    </div>
  )
}

export function ReviewPage() {
  const { t } = useTranslation()
  const [queue, setQueue] = useState<CardResponse[]>([])
  const [reviewedCount, setReviewedCount] = useState(0)
  const [isLoading, setIsLoading] = useState(true)
  const [sessionDone, setSessionDone] = useState(false)
  const [sessionStartedAt] = useState(() => Date.now())
  const [durationMs, setDurationMs] = useState(0)

  // Р—Р°РіСЂСѓР¶Р°РµРј РѕС‡РµСЂРµРґСЊ СЃ СЃРµСЂРІРµСЂР°
  const fetchQueue = useCallback(async () => {
    try {
      const cards = await apiGetDueCards()
      return cards
    } catch {
      toast.error(t('common.error'))
      return []
    }
  }, [t])

  // РџРµСЂРІРёС‡РЅР°СЏ Р·Р°РіСЂСѓР·РєР°
  useEffect(() => {
    fetchQueue().then((cards) => {
      setQueue(sortQueue(cards))
      setIsLoading(false)
    })
  }, [fetchQueue])

  const current = queue[0] as CardResponse | undefined
  const counts = getCounts(queue)

  async function handleReviewed() {
    const rest = queue.slice(1)
    const fresh = await fetchQueue()
    const existingIds = new Set(rest.map((card) => card.id))
    const added = fresh.filter((card) => !existingIds.has(card.id))
    const updated = new Map(fresh.map((card) => [card.id, card]))
    const next = sortQueue([...rest, ...added].map((card) => updated.get(card.id) ?? card))
    setQueue(next)
    setReviewedCount((count) => count + 1)
    if (next.length === 0) {
      setDurationMs(Date.now() - sessionStartedAt)
      setSessionDone(true)
    }
  }

  if (isLoading) {
    return (
      <div className="flex items-center justify-center h-64 text-sm text-muted-foreground">
        {t('common.loading')}
      </div>
    )
  }

  return (
    <div className="max-w-lg mx-auto px-4 md:px-8 py-8">
      <div className="flex items-center gap-3 mb-8">
        <Button asChild variant="ghost" size="icon-sm">
          <Link to="/">
            <ArrowLeft className="w-4 h-4" />
          </Link>
        </Button>
        <h1 className="text-xl font-bold text-foreground">{t('review.title')}</h1>
      </div>

      {queue.length === 0 && !sessionDone ? (
        <div className="flex flex-col items-center text-center py-16 animate-fade-in">
          <div className="w-16 h-16 rounded-full bg-emerald-500/10 flex items-center justify-center mb-4">
            <span className="text-3xl">рџЋ‰</span>
          </div>
          <p className="font-semibold text-foreground text-lg">{t('review.noDue')}</p>
          <p className="text-muted-foreground text-sm mt-1 mb-6">{t('review.noDueHint')}</p>
          <Button asChild variant="outline">
            <Link to="/">{t('review.backToDash')}</Link>
          </Button>
        </div>
      ) : sessionDone ? (
        <SessionComplete
          count={reviewedCount}
          durationMs={durationMs}
        />
      ) : current ? (
        <ReviewCard
          key={current.id}
          card={current}
          counts={counts}
          onReviewed={handleReviewed}
        />
      ) : null}
    </div>
  )
}
