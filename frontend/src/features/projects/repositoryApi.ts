import { apiFetch } from '@/api/client'
import type { RepositoryDetection } from '@/api/types'

export const repositoryApi = {
  detect: (projectId: string, url: string) =>
    apiFetch<RepositoryDetection>(`/projects/${projectId}/repository/detect`, {
      method: 'POST',
      body: JSON.stringify({ url }),
    }),
}
