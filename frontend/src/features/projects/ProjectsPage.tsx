import { FolderGit2 } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { useAuth } from '@/features/auth/useAuth'

/** "Mes projets". Phase 1 shows the empty state; the list and the wizard come in Phase 2. */
export function ProjectsPage() {
  const { user } = useAuth()

  return (
    <section className="flex flex-col gap-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-semibold">Mes projets</h1>
          {user && <p className="text-sm text-muted-foreground">Bonjour {user.firstName} !</p>}
        </div>
        <Button disabled title="Disponible dans la prochaine version">
          Nouveau projet
        </Button>
      </div>
      <div className="flex flex-col items-center gap-3 rounded-xl border border-dashed px-6 py-16 text-center">
        <FolderGit2 className="size-10 text-muted-foreground" aria-hidden />
        <h2 className="text-lg font-medium">Aucun projet, créez-en un</h2>
        <p className="max-w-md text-sm text-muted-foreground">
          Un projet contient le lien d&apos;un dépôt GitHub, GitLab ou Bitbucket. FlowLens en
          calculera les métriques DORA et les indicateurs d&apos;activité.
        </p>
      </div>
    </section>
  )
}
