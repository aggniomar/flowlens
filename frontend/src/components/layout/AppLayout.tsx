import { NavLink, Outlet } from 'react-router'
import { cn } from '@/lib/utils'

const navLinkClass = ({ isActive }: { isActive: boolean }) =>
  cn(
    'rounded-md px-3 py-2 text-sm font-medium transition-colors',
    isActive ? 'bg-primary text-primary-foreground' : 'text-muted-foreground hover:bg-muted',
  )

export function AppLayout() {
  return (
    <div className="flex min-h-screen flex-col">
      <header className="border-b">
        <nav className="mx-auto flex max-w-6xl items-center gap-2 px-4 py-3">
          <NavLink to="/" className="mr-6 text-lg font-semibold">
            FlowLens
          </NavLink>
          <NavLink to="/repositories" className={navLinkClass}>
            Mes projets
          </NavLink>
          <div className="ml-auto flex gap-2">
            <NavLink to="/login" className={navLinkClass}>
              Connexion
            </NavLink>
            <NavLink to="/register" className={navLinkClass}>
              Inscription
            </NavLink>
          </div>
        </nav>
      </header>
      <main className="mx-auto w-full max-w-6xl flex-1 px-4 py-8">
        <Outlet />
      </main>
    </div>
  )
}
