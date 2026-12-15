import { apiFetch } from '@/api/client'
import type { SyncJobResponse } from '@/api/types'

export const syncJobsQueryKey = (projectId: string) => ['sync-jobs', projectId] as const

export const syncApi = {
  start: (projectId: string) =>
    apiFetch<SyncJobResponse>(`/projects/${projectId}/sync`, { method: 'POST' }),
  list: (projectId: string) => apiFetch<SyncJobResponse[]>(`/projects/${projectId}/sync-jobs`),
  get: (jobId: string) => apiFetch<SyncJobResponse>(`/sync-jobs/${jobId}`),
}

/** A job still to finish: waiting, running, or stopped by a quota until it resumes. */
export function isInProgress(job: SyncJobResponse | undefined) {
  return (
    job !== undefined &&
    (job.status === 'Pending' ||
      job.status === 'Running' ||
      (job.status === 'Partial' && job.resumeAt !== null))
  )
}
