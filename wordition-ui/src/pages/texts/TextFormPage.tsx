import { useState } from 'react'
import { useNavigate, useParams, Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { ArrowLeft, Loader2 } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Input, Textarea, Label } from '@/components/ui/form-elements'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'
import { Switch } from '@/components/ui/switch-tabs'
import { apiCreateText, apiGetText, apiUpdateText } from '@/api/texts'
import { Language, type TextRequest } from '@/types'
import { toast } from 'sonner'

export function TextFormPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const { id } = useParams<{ id: string }>()
  const qc = useQueryClient()
  const isEdit = Boolean(id)

  const { data: existing } = useQuery({
    queryKey: ['text', id],
    queryFn: () => apiGetText(id!),
    enabled: isEdit,
  })

  const [draft, setDraft] = useState<{ id: string | undefined; value: TextRequest } | null>(null)
  const form: TextRequest = draft && draft.id === id ? draft.value : existing ? {
    title: existing.title,
    text: existing.tokens.map((token) => token.content).join(''),
    isPublic: existing.isPublic,
    language: existing.language,
  } : { title: '', text: '', isPublic: false, language: Language.English }

  const createMutation = useMutation({ mutationFn: apiCreateText })
  const updateMutation = useMutation({
    mutationFn: (data: TextRequest) => apiUpdateText(id!, data),
  })
  const loading = createMutation.isPending || updateMutation.isPending

  function set<K extends keyof TextRequest>(key: K, val: TextRequest[K]) {
    setDraft({ id, value: { ...form, [key]: val } })
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault()
    try {
      if (isEdit) {
        await updateMutation.mutateAsync(form)
      } else {
        await createMutation.mutateAsync(form)
      }
      qc.invalidateQueries({ queryKey: ['texts'] })
      toast.success(t('common.success'))
      navigate('/texts')
    } catch {
      toast.error(t('common.error'))
    }
  }

  return (
    <div className="max-w-2xl mx-auto px-4 md:px-8 py-8">
      <div className="flex items-center gap-3 mb-6">
        <Button asChild variant="ghost" size="icon-sm">
          <Link to="/texts">
            <ArrowLeft className="w-4 h-4" />
          </Link>
        </Button>
        <h1 className="text-xl font-bold text-foreground">
          {isEdit ? t('texts.editTitle') : t('texts.createTitle')}
        </h1>
      </div>

      <div className="bg-card border border-border rounded-xl p-6">
        <form onSubmit={handleSubmit} className="flex flex-col gap-5">
          <div className="flex flex-col gap-1.5">
            <Label htmlFor="title">{t('texts.titleField')}</Label>
            <Input
              id="title"
              value={form.title}
              onChange={(e) => set('title', e.target.value)}
              required
            />
          </div>

          <div className="flex flex-col gap-1.5">
            <Label>{t('texts.language')}</Label>
            <Select
              value={String(form.language)}
              onValueChange={(v) => set('language', Number(v) as Language)}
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
            <Label htmlFor="content">{t('texts.content')}</Label>
            <Textarea
              id="content"
              value={form.text}
              onChange={(e) => set('text', e.target.value)}
              rows={12}
              className="font-mono text-sm"
              required
            />
          </div>

          <div className="flex items-center justify-between py-2 px-3 bg-muted/50 rounded-lg">
            <Label htmlFor="isPublic" className="cursor-pointer">
              {t('texts.isPublic')}
            </Label>
            <Switch
              id="isPublic"
              checked={form.isPublic}
              onCheckedChange={(v) => set('isPublic', v)}
            />
          </div>

          <Button type="submit" disabled={loading} className="mt-1">
            {loading && <Loader2 className="w-4 h-4 animate-spin" />}
            {isEdit ? t('common.save') : t('common.create')}
          </Button>
        </form>
      </div>
    </div>
  )
}
