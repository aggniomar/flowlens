import { Navigate, Outlet, useLocation } from 'react-router'
import { useAuth } from './useAuth'

/** Route guard: anonymous visitors are sent to /login, then brought back. */
export function RequireAuth() {
  const { status } = useAuth()
  const location = useLocation()

  if (status === 'loading') {
    return <p className="text-muted-foreground">Chargement…</p>
  }

  if (status === 'anonymous') {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />
  }

  return <Outlet />
}
