import { useState, useRef, useEffect } from 'react'
import { useParams, Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { ArrowLeft, Loader2, Plus, X } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Input, Textarea, Label } from '@/components/ui/form-elements'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'
import { Skeleton } from '@/components/ui/badge-skeleton'
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogFooter,
} from '@/components/ui/dialog'
import { apiGetText } from '@/api/texts'
import { apiTranslate } from '@/api/translation'
import { apiCreateCard } from '@/api/cards'
import { Language, WordTokenType, type Token, type CardRequest } from '@/types'
import { toast } from 'sonner'

function extractContext(tokens: Token[], clickedPosition: number): string {
  const idx = tokens.findIndex((t) => t.position === clickedPosition)
  if (idx === -1) return ''
  let start = 0
  let end = tokens.length - 1
  for (let i = idx - 1; i >= 0; i--) {
    const c = tokens[i].content
    if (tokens[i].type === WordTokenType.Point && '.!?'.includes(c)) {
      start = i + 1
      break
    }
  }
  for (let i = idx + 1; i < tokens.length; i++) {
    const c = tokens[i].content
    if (tokens[i].type === WordTokenType.Point && '.!?'.includes(c)) {
      end = i
      break
    }
  }
  return tokens
    .slice(start, end + 1)
    .map((t) => t.content)
    .join('')
    .trim()
}

interface WordPopup {
  word: string
  context: string
  position: { top: number; left: number }
  translation: string | null
  definition: string | null
  loading: boolean
}

export function TextReaderPage() {
  const { t } = useTranslation()
  const { id } = useParams<{ id: string }>()
  const qc = useQueryClient()

  const { data: text, isLoading } = useQuery({
    queryKey: ['text', id],
    queryFn: () => apiGetText(id!),
  })

  const [popup, setPopup] = useState<WordPopup | null>(null)
  const [addCardOpen, setAddCardOpen] = useState(false)
  const [addCardForm, setAddCardForm] = useState<CardRequest | null>(null)
  const [addCardLoading, setAddCardLoading] = useState(false)
  const containerRef = useRef<HTMLDivElement>(null)
  const popupRef = useRef<HTMLDivElement>(null)

  const targetLang =
    text?.language === Language.English ? Language.Russian : Language.English

  async function handleWordClick(token: Token, el: HTMLElement) {
    if (!text) return
    const context = extractContext(text.tokens, token.position)
    const rect = el.getBoundingClientRect()
    const containerRect = containerRef.current?.getBoundingClientRect() ?? { top: 0, left: 0 }

    setPopup({
      word: token.content,
      context,
      position: {
        top: rect.bottom - containerRect.top + 8,
        left: Math.min(rect.left - containerRect.left, window.innerWidth - 300),
      },
      translation: null,
      definition: null,
      loading: true,
    })

    try {
      const res = await apiTranslate(token.content, text.language, targetLang, context || undefined)
      setPopup((prev) =>
        prev?.word === token.content
          ? { ...prev, translation: res.translation, definition: res.definition ?? null, loading: false }
          : prev
      )
    } catch {
      setPopup((prev) =>
        prev?.word === token.content ? { ...prev, loading: false } : prev
      )
    }
  }

  useEffect(() => {
    function handleClickOutside(e: MouseEvent) {
      if (popupRef.current && !popupRef.current.contains(e.target as Node)) {
        setPopup(null)
      }
    }
    if (popup) document.addEventListener('mousedown', handleClickOutside)
    return () => document.removeEventListener('mousedown', handleClickOutside)
  }, [popup])

  function openAddCard() {
    if (!popup || !text) return
    setAddCardForm({
      word: popup.word,
      translation: popup.translation ?? '',
      definition: popup.definition ?? '',
      contextSentence: popup.context,
      sourceLanguage: text.language,
      translationLanguage: targetLang,
    })
    setAddCardOpen(true)
    setPopup(null)
  }

  async function handleAddCard() {
    if (!addCardForm) return
    setAddCardLoading(true)
    try {
      await apiCreateCard(addCardForm)
      qc.invalidateQueries({ queryKey: ['cards'] })
      toast.success(t('common.success'))
      setAddCardOpen(false)
    } catch {
      toast.error(t('common.error'))
    } finally {
      setAddCardLoading(false)
    }
  }

  if (isLoading) {
    return (
      <div className="max-w-2xl mx-auto px-4 md:px-8 py-8 flex flex-col gap-3">
        <Skeleton className="h-8 w-48" />
        <Skeleton className="h-4 w-full mt-4" />
        <Skeleton className="h-4 w-full" />
        <Skeleton className="h-4 w-3/4" />
      </div>
    )
  }

  if (!text) return null

  return (
    <div className="max-w-2xl mx-auto px-4 md:px-8 py-8">
      <div className="flex items-center gap-3 mb-6">
        <Button asChild variant="ghost" size="icon-sm">
          <Link to="/texts">
            <ArrowLeft className="w-4 h-4" />
          </Link>
        </Button>
        <h1 className="text-xl font-bold text-foreground truncate">{text.title}</h1>
      </div>

      <p className="text-xs text-muted-foreground mb-6 bg-accent/40 rounded-lg px-3 py-2">
        {t('reader.translation')} вЂ” {t('lang.' + (targetLang === Language.Russian ? 'russian' : 'english'))}. РќР°Р¶РёРјР°Р№ РЅР° СЃР»РѕРІР° РґР»СЏ РїРµСЂРµРІРѕРґР°.
      </p>

      <div ref={containerRef} className="relative bg-card border border-border rounded-xl p-6">
        <div
          className="text-base leading-8 text-foreground whitespace-pre-wrap"
          style={{ fontFamily: 'inherit' }}
        >
          {text.tokens.map((token) => {
            if (token.type === WordTokenType.Word) {
              return (
                <span
                  key={token.position}
                  className={`word-token${popup?.word === token.content ? ' active' : ''}`}
                  onClick={(e) => handleWordClick(token, e.currentTarget)}
                >
                  {token.content}
                </span>
              )
            }
            return (
              <span key={token.position} style={{ whiteSpace: 'pre-wrap' }}>
                {token.content}
              </span>
            )
          })}
        </div>

        {popup && (
          <div
            ref={popupRef}
            className="absolute z-20 w-72 bg-card border border-border rounded-xl shadow-2xl p-4 animate-fade-in"
            style={{ top: popup.position.top, left: Math.max(0, popup.position.left) }}
          >
            <div className="flex items-start justify-between gap-2 mb-3">
              <div className="min-w-0 flex-1">
                <p className="font-bold text-foreground">{popup.word}</p>
                {popup.loading ? (
                  <div className="flex items-center gap-1.5 mt-1.5">
                    <Loader2 className="w-3 h-3 animate-spin text-muted-foreground" />
                    <span className="text-xs text-muted-foreground">{t('reader.loading')}</span>
                  </div>
                ) : popup.translation ? (
                  <p className="text-sm text-primary mt-1">{popup.translation}</p>
                ) : (
                  <p className="text-xs text-muted-foreground mt-1">{t('reader.noTranslation')}</p>
                )}
                {popup.definition && (
                  <p className="text-xs text-muted-foreground mt-1.5 line-clamp-2">{popup.definition}</p>
                )}
                {popup.context && (
                  <p className="text-xs text-muted-foreground/60 mt-2 italic line-clamp-2">
                    "{popup.context}"
                  </p>
                )}
              </div>
              <div className="flex items-center gap-1 shrink-0">
                {!popup.loading && popup.translation && (
                  <Button
                    size="icon-sm"
                    variant="ghost"
                    className="text-primary hover:bg-primary hover:text-primary-foreground"
                    onClick={openAddCard}
                    title={t('reader.addToCard')}
                  >
                    <Plus className="w-4 h-4" />
                  </Button>
                )}
                <Button
                  size="icon-sm"
                  variant="ghost"
                  onClick={() => setPopup(null)}
                >
                  <X className="w-3.5 h-3.5" />
                </Button>
              </div>
            </div>
          </div>
        )}
      </div>

      <Dialog open={addCardOpen} onOpenChange={setAddCardOpen}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>{t('reader.addCardTitle')}</DialogTitle>
          </DialogHeader>
          {addCardForm && (
            <div className="flex flex-col gap-4">
              <div className="grid grid-cols-2 gap-3">
                <div className="flex flex-col gap-1.5">
                  <Label>{t('cards.sourceLanguage')}</Label>
                  <Select
                    value={String(addCardForm.sourceLanguage)}
                    onValueChange={(v) =>
                      setAddCardForm((f) => f && { ...f, sourceLanguage: Number(v) as Language })
                    }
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
                    value={String(addCardForm.translationLanguage)}
                    onValueChange={(v) =>
                      setAddCardForm((f) => f && { ...f, translationLanguage: Number(v) as Language })
                    }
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
                <Label>{t('cards.word')}</Label>
                <Input
                  value={addCardForm.word}
                  onChange={(e) => setAddCardForm((f) => f && { ...f, word: e.target.value })}
                />
              </div>
              <div className="flex flex-col gap-1.5">
                <Label>{t('cards.translation')}</Label>
                <Input
                  value={addCardForm.translation}
                  onChange={(e) => setAddCardForm((f) => f && { ...f, translation: e.target.value })}
                />
              </div>
              {addCardForm.definition && (
                <div className="flex flex-col gap-1.5">
                  <Label>{t('cards.definition')}</Label>
                  <Textarea
                    value={addCardForm.definition}
                    onChange={(e) => setAddCardForm((f) => f && { ...f, definition: e.target.value })}
                    rows={2}
                  />
                </div>
              )}
              <div className="flex flex-col gap-1.5">
                <Label>{t('cards.context')}</Label>
                <Textarea
                  value={addCardForm.contextSentence}
                  onChange={(e) =>
                    setAddCardForm((f) => f && { ...f, contextSentence: e.target.value })
                  }
                  rows={2}
                />
              </div>
            </div>
          )}
          <DialogFooter>
            <Button variant="outline" onClick={() => setAddCardOpen(false)}>
              {t('common.cancel')}
            </Button>
            <Button onClick={handleAddCard} disabled={addCardLoading}>
              {addCardLoading && <Loader2 className="w-4 h-4 animate-spin" />}
              {t('common.create')}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  )
}
