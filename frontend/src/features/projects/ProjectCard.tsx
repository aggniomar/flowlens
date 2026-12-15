import { Link } from 'react-router'
import type { ProjectResponse } from '@/api/types'
import { cn } from '@/lib/utils'
import { projectStatusClasses, projectStatusLabels } from './projectStatus'

const dateFormat = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium', timeStyle: 'short' })

function visibilityLabel(isPrivate: boolean | null) {
  if (isPrivate === null) {
    return '—'
  }
  return isPrivate ? 'Privé' : 'Public'
}

/** One project of "Mes projets" (EF-13): name, provider, visibility, state and last sync. */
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
      </Link>
    </li>
  )
}
