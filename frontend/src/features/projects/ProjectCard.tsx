import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import type { DoraKey, ProjectResponse } from '@/api/types'
import { cn } from '@/lib/utils'
import { formatMetric, metricsApi, metricsQueryKey, type Period } from './metricsApi'
import { projectStatusClasses, projectStatusLabels } from './projectStatus'

const dateFormat = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium', timeStyle: 'short' })

function visibilityLabel(isPrivate: boolean | null) {
  if (isPrivate === null) {
    return '—'
  }
  return isPrivate ? 'Privé' : 'Public'
}

const last30Days: Period = { preset: '30', from: '', to: '' }

/** Deployment frequency and lead time of the last 30 days; "—" while loading or when they cannot be loaded. */
function DoraSummary({ projectId, lastSyncAt }: { projectId: string; lastSyncAt: string }) {
  // Same key as the project page: opening the project shows them at once.
  const dora = useQuery({
    queryKey: [...metricsQueryKey(projectId, last30Days, lastSyncAt), 'dora'],
    queryFn: () => metricsApi.dora(projectId, last30Days),
  })
  const value = (key: DoraKey) => {
    const metric = dora.data?.metrics.find((m) => m.key === key)
    return metric ? formatMetric(metric) : '—'
  }

  return (
    <dl className="grid grid-cols-2 gap-2 border-t pt-3 text-xs">
      <div>
        <dt className="text-muted-foreground">Déploiements (30 j)</dt>
        <dd className="font-medium">{value('deploymentFrequency')}</dd>
      </div>
      <div>
        <dt className="text-muted-foreground">Délai de livraison (30 j)</dt>
        <dd className="font-medium">{value('changeLeadTime')}</dd>
      </div>
    </dl>
  )
}

/** One project of "Mes projets" (EF-13): name, provider, visibility, state, last sync and two DORA values. */
export function ProjectCard({ project }: { project: ProjectResponse }) {
  return (
    <li>
      <Link
        to={`/projects/${project.id}`}
        className="flex h-full flex-col gap-3 rounded-xl border p-5 transition-colors hover:bg-muted/50 focus-visible:ring-3 focus-visible:ring-ring/50 focus-visible:outline-none"
      >
        <div className="flex items-start justify-between gap-3">
          <h2 className="font-semibold break-words">{project.name}</h2>
          <span
            className={cn(
              'shrink-0 rounded-full px-2.5 py-0.5 text-xs font-medium',
              projectStatusClasses[project.status],
            )}
          >
            {projectStatusLabels[project.status]}
          </span>
        </div>
        {project.description && (
          <p className="line-clamp-2 text-sm text-muted-foreground">{project.description}</p>
        )}
        <dl className="mt-auto grid grid-cols-3 gap-2 text-xs">
          <div>
            <dt className="text-muted-foreground">Fournisseur</dt>
            <dd>{project.provider ?? '—'}</dd>
          </div>
          <div>
            <dt className="text-muted-foreground">Visibilité</dt>
            <dd>{visibilityLabel(project.isPrivate)}</dd>
          </div>
          <div>
            <dt className="text-muted-foreground">Dernière synchro</dt>
            <dd>{project.lastSyncAt ? dateFormat.format(new Date(project.lastSyncAt)) : '—'}</dd>
          </div>
        </dl>
        {project.lastSyncAt !== null && (
          <DoraSummary projectId={project.id} lastSyncAt={project.lastSyncAt} />
        )}
      </Link>
    </li>
  )
}
