import { Link } from 'react-router'
import { buttonVariants } from '@/components/ui/button'
import { useAuth } from '@/features/auth/useAuth'
import { ProviderBadge } from '@/features/projects/ProviderBadge'

export function HomePage() {
  const { status } = useAuth()

  return (
    <section className="mx-auto flex max-w-2xl flex-col items-center gap-6 py-16 text-center">
      <h1 className="text-4xl font-semibold tracking-tight">
        Mesurez la performance de vos livraisons
      </h1>
      <p className="text-lg text-muted-foreground">
        Collez le lien de votre dépôt GitHub ou GitLab : FlowLens calcule les 5 métriques DORA et
        les indicateurs d&apos;activité de votre équipe.
      </p>
      <ul
        className="flex flex-wrap items-center justify-center gap-x-6 gap-y-3 text-sm"
        aria-label="Plateformes prises en charge"
      >
        <li>
          <ProviderBadge provider="GitHub" host="github.com" isSelfHosted={false} />
        </li>
        <li>
          <ProviderBadge provider="GitLab" host="gitlab.com" isSelfHosted={false} />
        </li>
        <li className="flex items-center gap-2 text-muted-foreground">
          <ProviderBadge provider="Bitbucket" host="bitbucket.org" isSelfHosted={false} />
          <span className="rounded-full border bg-muted px-2 py-0.5 text-xs">
            Bientôt disponible
          </span>
        </li>
      </ul>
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
