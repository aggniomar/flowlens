import { NavLink, Outlet, ScrollRestoration, useNavigate } from 'react-router'
import { Button } from '@/components/ui/button'
import { useAuth } from '@/features/auth/useAuth'
import { cn } from '@/lib/utils'
import { AppFooter } from './AppFooter'
import { FlowLensMark } from './FlowLensMark'

const navLinkClass = ({ isActive }: { isActive: boolean }) =>
  cn(
    'rounded-md px-3 py-2 text-sm font-medium whitespace-nowrap transition-colors',
    isActive ? 'bg-primary text-primary-foreground' : 'text-muted-foreground hover:bg-muted',
  )

export function AppLayout() {
  const { status, user, logout } = useAuth()
  const navigate = useNavigate()

  const onLogout = async () => {
    await logout()
    navigate('/login', { replace: true })
  }

  return (
    <div className="flex min-h-screen flex-col overflow-x-clip">
      <header className="border-b">
        <nav className="mx-auto flex max-w-6xl flex-wrap items-center gap-2 px-4 py-3">
          <NavLink to="/" className="mr-2 flex items-center gap-2 text-lg sm:mr-6 font-semibold">
            <FlowLensMark className="size-6" />
            FlowLens
          </NavLink>
          {status === 'authenticated' && (
            <NavLink to="/projects" className={navLinkClass}>
              Mes projets
            </NavLink>
          )}
          <div className="ml-auto flex items-center gap-2">
            {status === 'authenticated' && user && (
              <>
                <NavLink to="/profile" className={navLinkClass}>
                  {user.firstName} {user.lastName}
                </NavLink>
                <Button variant="outline" onClick={onLogout}>
                  Déconnexion
                </Button>
              </>
            )}
            {status === 'anonymous' && (
              <>
                <NavLink to="/login" className={navLinkClass}>
                  Connexion
                </NavLink>
                <NavLink to="/register" className={navLinkClass}>
                  Inscription
                </NavLink>
              </>
            )}
          </div>
        </nav>
      </header>
      <main className="mx-auto w-full max-w-6xl flex-1 px-4 py-8">
        <Outlet />
      </main>
      <AppFooter />
      {/* A new page opens at its top, or at the part named in the link (/#etapes). */}
      <ScrollRestoration />
    </div>
  )
}
