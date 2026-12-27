import { useQuery } from '@tanstack/react-query'
import { FolderGit2, Plus } from 'lucide-react'
import { Link } from 'react-router'
import { Alert } from '@/components/ui/alert'
import { buttonVariants } from '@/components/ui/button'
import { useAuth } from '@/features/auth/useAuth'
import { ProjectCard } from './ProjectCard'
import { projectsApi, projectsQueryKey } from './projectsApi'

/** "Mes projets" (EF-13): the current user's projects as cards, or the empty state. */
export function ProjectsPage() {
  const { user } = useAuth()
  const projects = useQuery({ queryKey: projectsQueryKey, queryFn: projectsApi.list })

  return (
    <section className="flex flex-col gap-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-semibold">Mes projets</h1>
          {user && <p className="text-sm text-muted-foreground">Bonjour {user.firstName} !</p>}
        </div>
        <Link to="/projects/new" className={buttonVariants()}>
          <Plus aria-hidden />
          Nouveau projet
        </Link>
      </div>

      {projects.isPending && <p className="text-sm text-muted-foreground">Chargement…</p>}

      {projects.isError && (
        <Alert variant="error">Impossible de charger vos projets. Réessayez dans un instant.</Alert>
      )}

      {projects.data?.length === 0 && (
        <div className="flex flex-col items-center gap-3 rounded-xl border border-dashed px-6 py-16 text-center">
          <FolderGit2 className="size-10 text-muted-foreground" aria-hidden />
          <h2 className="text-lg font-medium">Aucun projet, créez-en un</h2>
          <p className="max-w-md text-sm text-muted-foreground">
            Un projet contient le lien d&apos;un dépôt GitHub ou GitLab (Bitbucket : bientôt
            disponible). FlowLens en calculera les métriques DORA et les indicateurs
            d&apos;activité.
          </p>
        </div>
      )}

      {projects.data && projects.data.length > 0 && (
        <ul className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3" aria-label="Projets">
          {projects.data.map((project) => (
            <ProjectCard key={project.id} project={project} />
          ))}
        </ul>
      )}
    </section>
  )
}
