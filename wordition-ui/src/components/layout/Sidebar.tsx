import { NavLink, useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { LayoutDashboard, CreditCard, BookOpen, Settings, LogOut, GraduationCap } from 'lucide-react'
import { cn } from '@/lib/utils'
import { useAuthStore } from '@/store/authStore'
import { apiLogout } from '@/api/auth'
import { useQuery } from '@tanstack/react-query'
import { apiGetDueCards } from '@/api/cards'

export function Sidebar() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const logout = useAuthStore((s) => s.logout)
  const user = useAuthStore((s) => s.user)

  const { data: dueCards } = useQuery({
    queryKey: ['cards', 'due'],
    queryFn: apiGetDueCards,
    staleTime: 1000 * 60,
  })

  const dueCount = dueCards?.length ?? 0

  async function handleLogout() {
    try {
      await apiLogout()
    } finally {
      logout()
      navigate('/login')
    }
  }

  const links = [
    { to: '/', label: t('nav.dashboard'), icon: LayoutDashboard, exact: true },
    { to: '/cards', label: t('nav.cards'), icon: CreditCard, badge: dueCount },
    { to: '/texts', label: t('nav.texts'), icon: BookOpen },
    { to: '/settings', label: t('nav.settings'), icon: Settings },
  ]

  return (
    <aside className="hidden md:flex flex-col w-60 min-h-screen bg-card border-r border-border px-3 py-5 shrink-0">
      <div className="flex items-center gap-2.5 px-3 mb-8">
        <div className="w-8 h-8 rounded-lg bg-primary flex items-center justify-center">
          <GraduationCap className="w-4 h-4 text-primary-foreground" />
        </div>
        <span className="text-lg font-bold text-foreground tracking-tight">Wordition</span>
      </div>

      <nav className="flex-1 flex flex-col gap-1">
        {links.map(({ to, label, icon: Icon, badge, exact }) => (
          <NavLink
            key={to}
            to={to}
            end={exact}
            className={({ isActive }) =>
              cn(
                'flex items-center gap-3 px-3 py-2.5 rounded-lg text-sm font-medium transition-all duration-150',
                isActive
                  ? 'bg-primary/10 text-primary'
                  : 'text-muted-foreground hover:text-foreground hover:bg-muted'
              )
            }
          >
            <Icon className="w-4 h-4 shrink-0" />
            <span className="flex-1">{label}</span>
            {badge != null && badge > 0 && (
              <span className="flex h-5 min-w-5 items-center justify-center rounded-full bg-primary px-1.5 text-[10px] font-bold text-primary-foreground">
                {badge > 99 ? '99+' : badge}
              </span>
            )}
          </NavLink>
        ))}
      </nav>

      <div className="mt-4 border-t border-border pt-4">
        <div className="px-3 mb-3">
          <p className="text-xs text-muted-foreground truncate">{user?.login}</p>
          {user?.email && (
            <p className="text-xs text-muted-foreground/60 truncate">{user.email}</p>
          )}
        </div>
        <button
          onClick={handleLogout}
          className="flex w-full items-center gap-3 px-3 py-2.5 rounded-lg text-sm font-medium text-muted-foreground hover:text-destructive hover:bg-destructive/10 transition-all duration-150"
        >
          <LogOut className="w-4 h-4 shrink-0" />
          {t('nav.logout')}
        </button>
      </div>
    </aside>
  )
}
