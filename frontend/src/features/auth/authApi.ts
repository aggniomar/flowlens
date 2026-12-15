import { apiFetch, setSession } from '@/api/client'
import type { AuthResponse, CompanyDto, MessageResponse } from '@/api/types'

export interface RegisterPayload {
  firstName: string
  lastName: string
  email: string
  password: string
  confirmPassword: string
  phone: string
  jobTitle: string
  company: CompanyDto
}

const post = <T>(path: string, body?: unknown) =>
  apiFetch<T>(path, { method: 'POST', body: body === undefined ? undefined : JSON.stringify(body) })

export const authApi = {
  register: (payload: RegisterPayload) => post<MessageResponse>('/auth/register', payload),

  confirmEmail: (userId: string, token: string) =>
    post<MessageResponse>('/auth/confirm-email', { userId, token }),

  resendConfirmation: (email: string) =>
    post<MessageResponse>('/auth/resend-confirmation', { email }),

  async login(email: string, password: string) {
    const session = await post<AuthResponse>('/auth/login', { email, password })
    setSession(session)
    return session
  },

  async logout() {
    try {
      await post<void>('/auth/logout')
    } finally {
      setSession(null)
    }
  },

  forgotPassword: (email: string) => post<MessageResponse>('/auth/forgot-password', { email }),

  resetPassword: (userId: string, token: string, newPassword: string, confirmPassword: string) =>
    post<MessageResponse>('/auth/reset-password', { userId, token, newPassword, confirmPassword }),
}
