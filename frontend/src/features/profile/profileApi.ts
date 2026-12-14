import { apiFetch } from '@/api/client'
import type { CompanyDto, UserResponse } from '@/api/types'

export interface UpdateProfilePayload {
  firstName: string
  lastName: string
  phone: string
  jobTitle: string
  company: CompanyDto
}

export const profileApi = {
  get: () => apiFetch<UserResponse>('/me'),
  update: (payload: UpdateProfilePayload) =>
    apiFetch<UserResponse>('/me', { method: 'PUT', body: JSON.stringify(payload) }),
  delete: () => apiFetch<void>('/me', { method: 'DELETE' }),
}
