import { useState } from 'react'
import { useNavigate, useParams, Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { ArrowLeft, Loader2 } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Input, Textarea, Label } from '@/components/ui/form-elements'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'
import { apiCreateCard, apiGetCard, apiUpdateCard } from '@/api/cards'
import { Language, type CardRequest } from '@/types'
import { toast } from 'sonner'

interface CardFormProps {
  initial?: Partial<CardRequest>
  onSubmit: (data: CardRequest) => Promise<void>
  loading: boolean
  submitLabel: string
}

function CardForm({ initial, onSubmit, loading, submitLabel }: CardFormProps) {
  const { t } = useTranslation()
  const [form, setForm] = useState<CardRequest>({
    word: initial?.word ?? '',
    translation: initial?.translation ?? '',
    definition: initial?.definition ?? '',
    contextSentence: initial?.contextSentence ?? '',
    sourceLanguage: initial?.sourceLanguage ?? Language.English,
    translationLanguage: initial?.translationLanguage ?? Language.Russian,
  })

  function set<K extends keyof CardRequest>(key: K, val: CardRequest[K]) {
    setForm((prev) => ({ ...prev, [key]: val }))
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault()
    await onSubmit(form)
  }

  return (
    <form onSubmit={handleSubmit} className="flex flex-col gap-5">
      <div className="grid grid-cols-2 gap-3">
        <div className="flex flex-col gap-1.5">
          <Label>{t('cards.sourceLanguage')}</Label>
          <Select
            value={String(form.sourceLanguage)}
            onValueChange={(v) => set('sourceLanguage', Number(v) as Language)}
          >
            <SelectTrigger>
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value={String(Language.English)}>{t('lang.english')}</SelectItem>
              <SelectItem value={String(Language.Russian)}>{t('lang.russian')}</SelectItem>
            </SelectContent>
          </Select>
        </div>

        <div className="flex flex-col gap-1.5">
          <Label>{t('cards.targetLanguage')}</Label>
          <Select
            value={String(form.translationLanguage)}
            onValueChange={(v) => set('translationLanguage', Number(v) as Language)}
          >
            <SelectTrigger>
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value={String(Language.Russian)}>{t('lang.russian')}</SelectItem>
              <SelectItem value={String(Language.English)}>{t('lang.english')}</SelectItem>
            </SelectContent>
          </Select>
        </div>
      </div>

      <div className="flex flex-col gap-1.5">
        <Label htmlFor="word">{t('cards.word')}</Label>
        <Input
          id="word"
          value={form.word}
          onChange={(e) => set('word', e.target.value)}
          required
        />
      </div>

      <div className="flex flex-col gap-1.5">
        <Label htmlFor="translation">{t('cards.translation')}</Label>
        <Input
          id="translation"
          value={form.translation}
          onChange={(e) => set('translation', e.target.value)}
          required
        />
      </div>

      <div className="flex flex-col gap-1.5">
        <Label htmlFor="definition">
          {t('cards.definition')}{' '}
          <span className="text-muted-foreground font-normal">({t('cards.optional')})</span>
        </Label>
        <Textarea
          id="definition"
          value={form.definition}
          onChange={(e) => set('definition', e.target.value)}
          rows={2}
        />
      </div>

      <div className="flex flex-col gap-1.5">
        <Label htmlFor="context">
          {t('cards.context')}{' '}
          <span className="text-muted-foreground font-normal">({t('cards.optional')})</span>
        </Label>
        <Textarea
          id="context"
          value={form.contextSentence}
          onChange={(e) => set('contextSentence', e.target.value)}
          rows={2}
        />
      </div>

      <Button type="submit" disabled={loading} className="mt-1">
        {loading && <Loader2 className="w-4 h-4 animate-spin" />}
        {submitLabel}
      </Button>
    </form>
  )
}

export function CardFormPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const { id } = useParams<{ id: string }>()
  const qc = useQueryClient()
  const isEdit = Boolean(id)

  const { data: existing } = useQuery({
    queryKey: ['card', id],
    queryFn: () => apiGetCard(id!),
    enabled: isEdit,
  })

  const initial = existing
    ? {
        word: existing.word,
        translation: existing.translation,
        definition: existing.definition ?? '',
        contextSentence: existing.contextSentence ?? '',
        sourceLanguage: existing.language === Language.Russian ? Language.English : Language.Russian,
        translationLanguage: existing.language,
      }
    : undefined

  const createMutation = useMutation({ mutationFn: apiCreateCard })
  const updateMutation = useMutation({ mutationFn: ({ data }: { data: CardRequest }) => apiUpdateCard(id!, data) })
  const loading = createMutation.isPending || updateMutation.isPending

  async function handleSubmit(data: CardRequest) {
    try {
      if (isEdit) {
        await updateMutation.mutateAsync({ data })
      } else {
        await createMutation.mutateAsync(data)
      }
      qc.invalidateQueries({ queryKey: ['cards'] })
      toast.success(t('common.success'))
      navigate('/cards')
    } catch {
      toast.error(t('common.error'))
    }
  }

  return (
    <div className="max-w-lg mx-auto px-4 md:px-8 py-8">
      <div className="flex items-center gap-3 mb-6">
        <Button asChild variant="ghost" size="icon-sm">
          <Link to="/cards">
            <ArrowLeft className="w-4 h-4" />
          </Link>
        </Button>
        <h1 className="text-xl font-bold text-foreground">
          {isEdit ? t('cards.editTitle') : t('cards.createTitle')}
        </h1>
      </div>

      <div className="bg-card border border-border rounded-xl p-6">
        <CardForm
          key={isEdit ? existing?.id ?? 'loading' : 'new'}
          initial={initial}
          onSubmit={handleSubmit}
          loading={loading}
          submitLabel={isEdit ? t('common.save') : t('common.create')}
        />
      </div>
    </div>
  )
}

export { CardForm }
