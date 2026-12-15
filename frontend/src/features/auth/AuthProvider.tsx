import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { onSessionChange, refreshSession } from '@/api/client'
import type { UserResponse } from '@/api/types'
import { authApi } from './authApi'
import { AuthContext, type AuthStatus } from './authContext'

interface AuthState {
  status: AuthStatus
  user: UserResponse | null
}

/** Keeps the current user. On start-up it tries to resume the session with the refresh cookie. */
export function AuthProvider({ children }: { children: ReactNode }) {
  const [state, setState] = useState<AuthState>({ status: 'loading', user: null })

  useEffect(() => {
    const unsubscribe = onSessionChange((session) =>
      setState(
        session
          ? { status: 'authenticated', user: session.user }
          : { status: 'anonymous', user: null },
      ),
    )
    void refreshSession()
    return unsubscribe
  }, [])

  const logout = useCallback(() => authApi.logout(), [])
  const setUser = useCallback(
    (user: UserResponse) => setState({ status: 'authenticated', user }),
    [],
  )

  const value = useMemo(() => ({ ...state, logout, setUser }), [state, logout, setUser])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
