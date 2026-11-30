import { NavLink } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { LayoutDashboard, CreditCard, BookOpen, Settings } from 'lucide-react'
import { cn } from '@/lib/utils'
import { useQuery } from '@tanstack/react-query'
import { apiGetDueCards } from '@/api/cards'

export function BottomNav() {
  const { t } = useTranslation()

  const { data: dueCards } = useQuery({
    queryKey: ['cards', 'due'],
    queryFn: apiGetDueCards,
    staleTime: 1000 * 60,
  })

  const dueCount = dueCards?.length ?? 0

  const links = [
    { to: '/', label: t('nav.dashboard'), icon: LayoutDashboard, exact: true },
    { to: '/cards', label: t('nav.cards'), icon: CreditCard, badge: dueCount },
    { to: '/texts', label: t('nav.texts'), icon: BookOpen },
    { to: '/settings', label: t('nav.settings'), icon: Settings },
  ]

  return (
    <nav className="md:hidden fixed bottom-0 left-0 right-0 z-40 bg-card border-t border-border px-2 pb-safe">
      <div className="flex items-center justify-around h-16">
        {links.map(({ to, label, icon: Icon, badge, exact }) => (
          <NavLink
            key={to}
            to={to}
            end={exact}
            className={({ isActive }) =>
              cn(
                'flex flex-col items-center gap-1 px-3 py-1.5 rounded-lg text-xs font-medium transition-all duration-150 relative',
                isActive ? 'text-primary' : 'text-muted-foreground'
              )
            }
          >
            <div className="relative">
              <Icon className="w-5 h-5" />
              {badge != null && badge > 0 && (
                <span className="absolute -top-1.5 -right-1.5 flex h-4 min-w-4 items-center justify-center rounded-full bg-primary px-1 text-[9px] font-bold text-primary-foreground">
                  {badge > 99 ? '99+' : badge}
                </span>
              )}
            </div>
            <span>{label}</span>
          </NavLink>
        ))}
      </div>
    </nav>
  )
}
