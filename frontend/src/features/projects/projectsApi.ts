import { apiFetch } from '@/api/client'
import type { ProjectResponse } from '@/api/types'

export interface CreateProjectPayload {
  name: string
  description: string | null
}

export type UpdateProjectPayload = Partial<CreateProjectPayload>

export const projectsQueryKey = ['projects'] as const

export const projectsApi = {
  list: () => apiFetch<ProjectResponse[]>('/projects'),
  get: (id: string) => apiFetch<ProjectResponse>(`/projects/${id}`),
  create: (payload: CreateProjectPayload) =>
    apiFetch<ProjectResponse>('/projects', { method: 'POST', body: JSON.stringify(payload) }),
  update: (id: string, payload: UpdateProjectPayload) =>
    apiFetch<ProjectResponse>(`/projects/${id}`, {
      method: 'PATCH',
      body: JSON.stringify(payload),
    }),
  delete: (id: string) => apiFetch<void>(`/projects/${id}`, { method: 'DELETE' }),
}
