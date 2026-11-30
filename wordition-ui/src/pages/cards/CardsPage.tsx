import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { Plus, Search, Pencil, Trash2, Zap, CreditCard } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/form-elements'
import { Badge, Skeleton } from '@/components/ui/badge-skeleton'
import { Tabs, TabsList, TabsTrigger, TabsContent } from '@/components/ui/switch-tabs'
import { apiGetAllCards, apiDeleteCard } from '@/api/cards'
import { Language, type CardResponse } from '@/types'
import { formatDate, isDue } from '@/lib/format'
import { useSettingsStore } from '@/store/settingsStore'
import { toast } from 'sonner'

function CardItem({
  card,
  onDelete,
}: {
  card: CardResponse
  onDelete: (id: string) => void
}) {
  const { t } = useTranslation()
  const { language } = useSettingsStore()
  const due = isDue(card.due)

  return (
    <div className="group bg-card border border-border rounded-xl p-4 flex items-start justify-between gap-3 hover:border-primary/30 transition-colors animate-fade-in">
      <div className="min-w-0 flex-1">
        <div className="flex items-center gap-2 mb-1 flex-wrap">
          <span className="font-semibold text-foreground truncate">{card.word}</span>
          {due && (
            <Badge variant="warning" className="shrink-0">
              <Zap className="w-2.5 h-2.5 mr-1" />
              {t('cards.due')}
            </Badge>
          )}
        </div>
        <p className="text-sm text-muted-foreground truncate">{card.translation}</p>
        {card.contextSentence && (
          <p className="text-xs text-muted-foreground/60 mt-1 truncate italic">
            {card.contextSentence}
          </p>
        )}
        <p className="text-xs text-muted-foreground/40 mt-1.5">
          {formatDate(card.createdAt, language)}
        </p>
      </div>
      <div className="flex items-center gap-1 shrink-0 opacity-0 group-hover:opacity-100 transition-opacity">
        <Button asChild variant="ghost" size="icon-sm">
          <Link to={`/cards/${card.id}/edit`}>
            <Pencil className="w-3.5 h-3.5" />
          </Link>
        </Button>
        <Button
          variant="ghost"
          size="icon-sm"
          className="hover:text-destructive hover:bg-destructive/10"
          onClick={() => onDelete(card.id)}
        >
          <Trash2 className="w-3.5 h-3.5" />
        </Button>
      </div>
    </div>
  )
}

function CardSkeleton() {
  return (
    <div className="bg-card border border-border rounded-xl p-4 flex flex-col gap-2">
      <Skeleton className="h-5 w-32" />
      <Skeleton className="h-4 w-24" />
    </div>
  )
}

export function CardsPage() {
  const { t } = useTranslation()
  const qc = useQueryClient()
  const [search, setSearch] = useState('')

  const { data: cards = [], isLoading } = useQuery({
    queryKey: ['cards', 'all'],
    queryFn: apiGetAllCards,
  })

  const deleteMutation = useMutation({
    mutationFn: apiDeleteCard,
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['cards'] })
      toast.success(t('common.success'))
    },
    onError: () => toast.error(t('common.error')),
  })

  function filterCards(lang: 'all' | Language) {
    let result = cards
    if (lang !== 'all') result = result.filter((c) => c.language === lang)
    if (search.trim()) {
      const q = search.toLowerCase()
      result = result.filter(
        (c) =>
          c.word.toLowerCase().includes(q) || c.translation.toLowerCase().includes(q)
      )
    }
    return result
  }

  const tabs = [
    { value: 'all', label: t('cards.all') },
    {
      value: Language.Russian,
      label: t('cards.english'),
    },
    {
      value: Language.English,
      label: t('cards.russian'),
    },
  ] as const

  return (
    <div className="max-w-2xl mx-auto px-4 md:px-8 py-8">
      <div className="flex items-center justify-between mb-6">
        <h1 className="text-2xl font-bold text-foreground">{t('cards.title')}</h1>
        <Button asChild size="sm">
          <Link to="/cards/new" className="gap-1.5">
            <Plus className="w-4 h-4" />
            <span className="hidden sm:inline">{t('cards.addCard')}</span>
          </Link>
        </Button>
      </div>

      <div className="relative mb-4">
        <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-muted-foreground pointer-events-none" />
        <Input
          placeholder={t('cards.search')}
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          className="pl-9"
        />
      </div>

      <Tabs defaultValue="all">
        <TabsList className="mb-1">
          {tabs.map((tab) => (
            <TabsTrigger key={String(tab.value)} value={String(tab.value)}>
              {tab.label}
              <span className="text-xs text-muted-foreground">
                {filterCards(tab.value as 'all' | Language).length}
              </span>
            </TabsTrigger>
          ))}
        </TabsList>

        {tabs.map((tab) => {
          const filtered = filterCards(tab.value as 'all' | Language)
          return (
            <TabsContent key={String(tab.value)} value={String(tab.value)}>
              {isLoading ? (
                <div className="flex flex-col gap-3">
                  {[1, 2, 3].map((i) => (
                    <CardSkeleton key={i} />
                  ))}
                </div>
              ) : filtered.length === 0 ? (
                <div className="flex flex-col items-center justify-center py-16 text-center">
                  <CreditCard className="w-10 h-10 text-muted-foreground/40 mb-3" />
                  <p className="text-muted-foreground text-sm">
                    {search ? t('cards.noResults') : t('cards.noCards')}
                  </p>
                </div>
              ) : (
                <div className="flex flex-col gap-3">
                  {filtered.map((card) => (
                    <CardItem
                      key={card.id}
                      card={card}
                      onDelete={(id) => deleteMutation.mutate(id)}
                    />
                  ))}
                </div>
              )}
            </TabsContent>
          )
        })}
      </Tabs>
    </div>
  )
}
