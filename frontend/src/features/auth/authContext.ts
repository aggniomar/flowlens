import { createContext } from 'react'
import type { UserResponse } from '@/api/types'

export type AuthStatus = 'loading' | 'authenticated' | 'anonymous'

export interface AuthContextValue {
  status: AuthStatus
  user: UserResponse | null
  logout: () => Promise<void>
  /** Replaces the cached user after a profile update. */
  setUser: (user: UserResponse) => void
}

export const AuthContext = createContext<AuthContextValue | null>(null)
