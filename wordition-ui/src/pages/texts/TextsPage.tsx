import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { Plus, Search, Pencil, Trash2, BookOpen, Globe, Lock } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/form-elements'
import { Badge, Skeleton } from '@/components/ui/badge-skeleton'
import { apiGetAllTexts, apiDeleteText } from '@/api/texts'
import { Language, type TextListResponse } from '@/types'
import { formatDate } from '@/lib/format'
import { useSettingsStore } from '@/store/settingsStore'
import { toast } from 'sonner'

function TextItem({
  text,
  onDelete,
}: {
  text: TextListResponse
  onDelete: (id: string) => void
}) {
  const { t } = useTranslation()
  const { language } = useSettingsStore()

  return (
    <div className="group bg-card border border-border rounded-xl p-4 flex items-start justify-between gap-3 hover:border-primary/30 transition-colors animate-fade-in">
      <div className="min-w-0 flex-1">
        <div className="flex items-center gap-2 mb-1 flex-wrap">
          <span className="font-semibold text-foreground truncate">{text.title}</span>
          <Badge variant={text.language === Language.English ? 'default' : 'secondary'}>
            {text.language === Language.English ? t('lang.english') : t('lang.russian')}
          </Badge>
          {text.isPublic ? (
            <Globe className="w-3 h-3 text-muted-foreground shrink-0" />
          ) : (
            <Lock className="w-3 h-3 text-muted-foreground shrink-0" />
          )}
        </div>
        <p className="text-xs text-muted-foreground/50 mt-1">
          {formatDate(text.createdAt, language)}
        </p>
      </div>

      <div className="flex items-center gap-1 shrink-0">
        <Button asChild variant="ghost" size="sm" className="opacity-0 group-hover:opacity-100 transition-opacity">
          <Link to={`/texts/${text.id}`}>{t('texts.read')}</Link>
        </Button>
        <Button asChild variant="ghost" size="icon-sm" className="opacity-0 group-hover:opacity-100 transition-opacity">
          <Link to={`/texts/${text.id}/edit`}>
            <Pencil className="w-3.5 h-3.5" />
          </Link>
        </Button>
        <Button
          variant="ghost"
          size="icon-sm"
          className="hover:text-destructive hover:bg-destructive/10 opacity-0 group-hover:opacity-100 transition-opacity"
          onClick={() => onDelete(text.id)}
        >
          <Trash2 className="w-3.5 h-3.5" />
        </Button>
      </div>
    </div>
  )
}

export function TextsPage() {
  const { t } = useTranslation()
  const qc = useQueryClient()
  const [search, setSearch] = useState('')

  const { data: texts = [], isLoading } = useQuery({
    queryKey: ['texts'],
    queryFn: apiGetAllTexts,
  })

  const deleteMutation = useMutation({
    mutationFn: apiDeleteText,
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['texts'] })
      toast.success(t('common.success'))
    },
    onError: () => toast.error(t('common.error')),
  })

  const filtered = search.trim()
    ? texts.filter((t) => t.title.toLowerCase().includes(search.toLowerCase()))
    : texts

  return (
    <div className="max-w-2xl mx-auto px-4 md:px-8 py-8">
      <div className="flex items-center justify-between mb-6">
        <h1 className="text-2xl font-bold text-foreground">{t('texts.title')}</h1>
        <Button asChild size="sm">
          <Link to="/texts/new" className="gap-1.5">
            <Plus className="w-4 h-4" />
            <span className="hidden sm:inline">{t('texts.addText')}</span>
          </Link>
        </Button>
      </div>

      <div className="relative mb-6">
        <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-muted-foreground pointer-events-none" />
        <Input
          placeholder={t('texts.search')}
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          className="pl-9"
        />
      </div>

      {isLoading ? (
        <div className="flex flex-col gap-3">
          {[1, 2, 3].map((i) => (
            <div key={i} className="bg-card border border-border rounded-xl p-4">
              <Skeleton className="h-5 w-48 mb-2" />
              <Skeleton className="h-3 w-20" />
            </div>
          ))}
        </div>
      ) : filtered.length === 0 ? (
        <div className="flex flex-col items-center justify-center py-16 text-center">
          <BookOpen className="w-10 h-10 text-muted-foreground/40 mb-3" />
          <p className="text-muted-foreground text-sm">
            {search ? t('texts.noResults') : t('texts.noTexts')}
          </p>
        </div>
      ) : (
        <div className="flex flex-col gap-3">
          {filtered.map((text) => (
            <TextItem
              key={text.id}
              text={text}
              onDelete={(id) => deleteMutation.mutate(id)}
            />
          ))}
        </div>
      )}
    </div>
  )
}
