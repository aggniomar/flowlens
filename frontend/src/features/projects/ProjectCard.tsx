import { useQuery } from '@tanstack/react-query'
import { FolderGit2, Globe, Lock } from 'lucide-react'
import { Link } from 'react-router'
import type { DoraKey, GitProvider, ProjectResponse } from '@/api/types'
import { cn } from '@/lib/utils'
import { DeleteProjectButton } from './DeleteProjectButton'
import { EditProjectButton } from './EditProjectButton'
import { formatMetric, metricsApi, metricsQueryKey, type Period } from './metricsApi'
import { projectStatusClasses, projectStatusLabels } from './projectStatus'
import { ProviderLogo } from './ProviderLogo'

const dateFormat = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium', timeStyle: 'short' })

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
    <dl className="grid grid-cols-2 gap-3">
      <div className="rounded-lg bg-muted/60 p-3.5">
        <dt className="text-xs text-muted-foreground">Déploiements (30 j)</dt>
        <dd className="mt-1 text-lg font-semibold">{value('deploymentFrequency')}</dd>
      </div>
      <div className="rounded-lg bg-muted/60 p-3.5">
        <dt className="text-xs text-muted-foreground">Délai de livraison (30 j)</dt>
        <dd className="mt-1 text-lg font-semibold">{value('changeLeadTime')}</dd>
      </div>
    </dl>
  )
}

/** The provider's logo, or a neutral folder until a repository is linked. */
function ProjectLogo({ provider }: { provider: string | null }) {
  if (provider === null) {
    return (
      <span className="flex size-13 shrink-0 items-center justify-center rounded-xl border bg-muted/60 text-muted-foreground">
        <FolderGit2 className="size-6" aria-hidden />
      </span>
    )
  }
  return (
    <ProviderLogo provider={provider as GitProvider} className="size-13 rounded-xl shadow-md" />
  )
}

/** One project of "Mes projets" (EF-13): name, provider, visibility, state, last sync, two DORA values,
    and its "Modifier" and "Supprimer" buttons (EF-15). */
export function ProjectCard({ project }: { project: ProjectResponse }) {
  const { provider, isPrivate, lastSyncAt } = project
  const VisibilityIcon = isPrivate ? Lock : Globe

  return (
    <li className="relative flex flex-col gap-5 rounded-2xl border p-6 transition-all hover:border-foreground/20 hover:shadow-lg hover:shadow-black/5 motion-reduce:transition-none">
      <div className="flex items-start gap-4">
        <ProjectLogo provider={provider} />
        <div className="min-w-0 flex-1">
          <h2 className="text-lg leading-snug font-semibold break-words">
            {/* The link covers the whole card; the buttons below stay above it. */}
            <Link
              to={`/projects/${project.id}`}
              className="outline-none after:absolute after:inset-0 after:rounded-2xl focus-visible:after:ring-3 focus-visible:after:ring-ring/50"
            >
              {project.name}
            </Link>
          </h2>
          <p className="mt-1 flex flex-wrap items-center gap-x-2 text-sm text-muted-foreground">
            <span>{provider ?? 'Aucun dépôt'}</span>
            {isPrivate !== null && (
              <span className="inline-flex items-center gap-1">
                <VisibilityIcon className="size-3.5" aria-hidden />
                <span>{isPrivate ? 'Privé' : 'Public'}</span>
              </span>
            )}
          </p>
        </div>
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
      {lastSyncAt !== null && <DoraSummary projectId={project.id} lastSyncAt={lastSyncAt} />}
      <div className="mt-auto flex flex-wrap items-center justify-between gap-3 border-t pt-4 text-xs text-muted-foreground">
        <span>
          {lastSyncAt
            ? `Dernière synchro : ${dateFormat.format(new Date(lastSyncAt))}`
            : 'Pas encore analysé'}
        </span>
        <span className="relative z-10 flex gap-2">
          <EditProjectButton project={project} size="sm" />
          <DeleteProjectButton projectId={project.id} name={project.name} size="sm" />
        </span>
      </div>
    </li>
  )
}
