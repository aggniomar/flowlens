import { apiFetch } from '@/api/client'
import type { AddRepositoryResponse, CredentialResponse, RepositoryDetection } from '@/api/types'

export interface AddRepositoryPayload {
  url: string
  /** A new token (checked, then saved encrypted for this host). */
  token: string | null
  /** Or a token already saved for this host. */
  credentialId: string | null
}

export const credentialsQueryKey = ['credentials'] as const

export const repositoryApi = {
  detect: (projectId: string, url: string) =>
    apiFetch<RepositoryDetection>(`/projects/${projectId}/repository/detect`, {
      method: 'POST',
      body: JSON.stringify({ url }),
    }),
  add: (projectId: string, payload: AddRepositoryPayload) =>
    apiFetch<AddRepositoryResponse>(`/projects/${projectId}/repository`, {
      method: 'POST',
      body: JSON.stringify(payload),
    }),
  credentials: () => apiFetch<CredentialResponse[]>('/credentials'),
}
