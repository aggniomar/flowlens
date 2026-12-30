import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { RefreshCw } from 'lucide-react'
import { lazy, Suspense, useEffect, useRef } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { ApiError } from '@/api/client'
import { Alert } from '@/components/ui/alert'
import { Button, buttonVariants } from '@/components/ui/button'
import { cn } from '@/lib/utils'
import { DeleteProjectButton } from './DeleteProjectButton'
import { EditProjectButton } from './EditProjectButton'
import { projectsApi, projectsQueryKey } from './projectsApi'
import { projectStatusClasses, projectStatusLabels } from './projectStatus'
import { isInProgress, syncApi, syncJobsQueryKey } from './syncApi'
import { SyncProgress } from './SyncProgress'

/** The dashboard and its charts (Recharts) are only downloaded when a project has data to show. */
const ProjectDashboard = lazy(() =>
  import('./ProjectDashboard').then((m) => ({ default: m.ProjectDashboard })),
)

/** While an analysis runs, the page asks for its progress every 2 seconds. */
const pollInterval = 2_000

/**
 * A project's page: its state, the last analysis with its progress, "Resynchroniser" (EF-32, EF-35)
 * and, once a first analysis is done, the DORA metrics and the activity (EF-37 to EF-39).
 */
export function ProjectPage() {
  const { id = '' } = useParams()
  const navigate = useNavigate()
  const queryClient = useQueryClient()

  const jobs = useQuery({
    queryKey: syncJobsQueryKey(id),
    queryFn: () => syncApi.list(id),
    refetchInterval: (query) => (isInProgress(query.state.data?.[0]) ? pollInterval : false),
  })
  const latest = jobs.data?.[0]
  const running = isInProgress(latest)
  // Waiting for a quota is not running: "Resynchroniser" then resumes the job at once (e.g. after adding a token).
  const busy = latest?.status === 'Pending' || latest?.status === 'Running'

  const project = useQuery({
    queryKey: [...projectsQueryKey, id],
    queryFn: () => projectsApi.get(id),
    refetchInterval: running ? pollInterval : false,
  })

  // The polling stops with the analysis, maybe before the project's new state and date were read: ask one last time.
  const wasRunning = useRef(false)
  useEffect(() => {
    if (wasRunning.current && !running) {
      void queryClient.invalidateQueries({ queryKey: projectsQueryKey })
    }
    wasRunning.current = running
  }, [running, queryClient])

  const resync = useMutation({
    mutationFn: () => syncApi.start(id),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: syncJobsQueryKey(id) })
      await queryClient.invalidateQueries({ queryKey: projectsQueryKey })
    },
  })

  if (project.isError) {
    const notFound = project.error instanceof ApiError && project.error.status === 404
    return (
      <Alert variant="error">
        {notFound
          ? 'Projet introuvable.'
          : 'Le serveur est injoignable. Réessayez dans un instant.'}
      </Alert>
    )
  }

  if (!project.data) {
    return <p className="text-sm text-muted-foreground">Chargement…</p>
  }

  const p = project.data
  return (
    <section className="mx-auto flex max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="flex min-w-0 flex-1 basis-60 flex-col gap-1">
          <h1 className="text-2xl font-semibold break-words">{p.name}</h1>
          {p.description && <p className="text-sm text-muted-foreground">{p.description}</p>}
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <span
            className={cn(
              'mr-1 rounded-full px-2.5 py-0.5 text-xs font-medium',
              projectStatusClasses[p.status],
            )}
          >
            {projectStatusLabels[p.status]}
          </span>
          <EditProjectButton project={p} />
          <DeleteProjectButton
            projectId={p.id}
            name={p.name}
            onDeleted={() => navigate('/projects')}
          />
        </div>
      </div>

      {p.provider === null ? (
        <div className="flex flex-col items-start gap-3 rounded-xl border p-5">
          <p className="text-sm">Ce projet n’a pas encore de dépôt.</p>
          <Link to={`/projects/${p.id}/repository`} className={buttonVariants()}>
            Ajouter un dépôt
          </Link>
        </div>
      ) : (
        <>
          {latest ? (
            <SyncProgress job={latest} />
          ) : (
            jobs.isSuccess && <p className="text-sm text-muted-foreground">Aucune analyse.</p>
          )}
          <div className="flex flex-col items-start gap-2">
            <Button
              variant="outline"
              onClick={() => resync.mutate()}
              disabled={busy || resync.isPending}
            >
              <RefreshCw className={cn('size-4', busy && 'animate-spin')} aria-hidden />
              Resynchroniser
            </Button>
            {resync.isError && (
              <Alert variant="error">
                {resync.error instanceof ApiError
                  ? (resync.error.problem?.title ?? 'La synchronisation n’a pas pu démarrer.')
                  : 'Le serveur est injoignable. Réessayez dans un instant.'}
              </Alert>
            )}
          </div>
        </>
      )}

      {p.lastSyncAt !== null && (
        <Suspense
          fallback={<p className="text-sm text-muted-foreground">Chargement des indicateurs…</p>}
        >
          <ProjectDashboard projectId={p.id} lastSyncAt={p.lastSyncAt} />
        </Suspense>
      )}

      <Link to="/projects" className="text-sm underline underline-offset-4">
        Retour à mes projets
      </Link>
    </section>
  )
}
