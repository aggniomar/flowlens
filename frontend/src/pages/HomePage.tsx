import { Link } from 'react-router'
import { buttonVariants } from '@/components/ui/button'
import { useAuth } from '@/features/auth/useAuth'

export function HomePage() {
  const { status } = useAuth()

  return (
    <section className="mx-auto flex max-w-2xl flex-col items-center gap-6 py-16 text-center">
      <h1 className="text-4xl font-semibold tracking-tight">
        Mesurez la performance de vos livraisons
      </h1>
      <p className="text-lg text-muted-foreground">
        Collez le lien de votre dépôt GitHub, GitLab ou Bitbucket : FlowLens calcule les 5 métriques
        DORA et les indicateurs d&apos;activité de votre équipe.
      </p>
      {status === 'authenticated' ? (
        <Link to="/projects" className={buttonVariants({ size: 'lg' })}>
          Voir mes projets
        </Link>
      ) : (
        <div className="flex gap-3">
          <Link to="/register" className={buttonVariants({ size: 'lg' })}>
            Créer un compte
          </Link>
          <Link to="/login" className={buttonVariants({ size: 'lg', variant: 'outline' })}>
            Se connecter
          </Link>
        </div>
      )}
    </section>
  )
}
