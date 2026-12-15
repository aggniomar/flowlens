import { CheckCircle2, Circle, Loader2, XCircle } from 'lucide-react'
import type { SyncJobResponse, SyncResourceProgress } from '@/api/types'
import { Alert } from '@/components/ui/alert'

const resourceLabels: Record<string, string> = {
  commits: 'Commits',
  pullRequests: 'Pull requests et revues',
  pipelines: 'Pipelines CI',
  deployments: 'Déploiements',
  releases: 'Releases',
  issues: 'Tickets',
  branches: 'Branches',
}

const jobLabels: Record<SyncJobResponse['status'], string> = {
  Pending: 'En attente',
  Running: 'Analyse en cours',
  Succeeded: 'Analyse terminée',
  Partial: 'Analyse partielle',
  Failed: 'Analyse échouée',
}

function ResourceIcon({ status }: { status: SyncResourceProgress['status'] }) {
  switch (status) {
    case 'Succeeded':
      return <CheckCircle2 className="size-4 text-green-600" aria-hidden />
    case 'Failed':
      return <XCircle className="size-4 text-red-600" aria-hidden />
    case 'Running':
      return <Loader2 className="size-4 animate-spin text-blue-600" aria-hidden />
    default:
      return <Circle className="size-4 text-muted-foreground" aria-hidden />
  }
}

function time(value: string) {
  return new Date(value).toLocaleTimeString('fr-FR', { hour: '2-digit', minute: '2-digit' })
}

/** "Analyse en cours": one line per resource with its state and the number of items collected (EF-35). */
export function SyncProgress({ job }: { job: SyncJobResponse }) {
  return (
    <section className="flex flex-col gap-4 rounded-xl border p-5" aria-label="Synchronisation">
      <h2 className="font-semibold">{jobLabels[job.status]}</h2>
      <ul className="flex flex-col gap-2">
        {job.resources.map((resource) => (
          <li
            key={resource.name}
            className="flex items-center justify-between gap-3 text-sm"
            aria-label={resourceLabels[resource.name] ?? resource.name}
          >
            <span className="flex items-center gap-2">
              <ResourceIcon status={resource.status} />
              {resourceLabels[resource.name] ?? resource.name}
            </span>
            <span className="tabular-nums text-muted-foreground">{resource.count}</span>
          </li>
        ))}
      </ul>
      {job.status === 'Partial' && job.resumeAt && (
        <Alert variant="info">
          Quota de l’API atteint : l’analyse reprendra seule vers {time(job.resumeAt)}.
        </Alert>
      )}
      {job.error && !(job.status === 'Partial' && job.resumeAt) && (
        <Alert variant={job.status === 'Failed' ? 'error' : 'info'}>{job.error}</Alert>
      )}
    </section>
  )
}
