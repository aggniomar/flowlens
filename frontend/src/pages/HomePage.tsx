import { Link } from 'react-router'
import { buttonVariants } from '@/components/ui/button'
import { useAuth } from '@/features/auth/useAuth'
import { DashboardPreview } from '@/features/home/DashboardPreview'
import { FlowDiagram } from '@/features/home/FlowDiagram'
import { MetricExplanations } from '@/features/home/MetricExplanations'
import { Reveal } from '@/features/home/Reveal'
import '@/features/home/home.css'

const steps = [
  { title: 'Collez le lien', text: 'GitHub ou GitLab, public ou privé.' },
  { title: 'FlowLens analyse', text: 'Commits, pull requests, pipelines et déploiements.' },
  { title: 'Lisez vos métriques', text: 'Chaque valeur indique comment elle est calculée.' },
]

/** Milliseconds before each step appears. */
const stepDelays = [120, 320, 0]

function Actions() {
  const { status } = useAuth()
  const size = 'h-10 px-4'

  if (status === 'authenticated') {
    return (
      <Link to="/projects" className={buttonVariants({ className: size })}>
        Voir mes projets
      </Link>
    )
  }
  return (
    <div className="flex gap-3">
      <Link to="/register" className={buttonVariants({ className: size })}>
        Créer un compte
      </Link>
      <Link to="/login" className={buttonVariants({ variant: 'outline', className: size })}>
        Se connecter
      </Link>
    </div>
  )
}

export function HomePage() {
  return (
    <div className="space-y-24 pt-6">
      <section className="flex flex-col gap-14 xl:flex-row xl:items-center xl:gap-11">
        <Reveal className="max-w-xl space-y-6 xl:w-[440px] xl:shrink-0">
          <h1 className="text-4xl leading-[1.08] font-semibold tracking-tight sm:text-[46px]">
            Mesurez la performance de vos livraisons
          </h1>
          <p className="text-lg text-muted-foreground">
            Collez le lien de votre dépôt GitHub ou GitLab : FlowLens calcule les 5 métriques DORA
            et les indicateurs d&apos;activité de votre équipe.
          </p>
          <ul className="sr-only" aria-label="Plateformes prises en charge">
            <li>GitHub</li>
            <li>GitLab</li>
            <li>Bitbucket (bientôt disponible)</li>
          </ul>
          <Actions />
        </Reveal>
        <FlowDiagram />
      </section>

      <DashboardPreview />

      <section id="etapes" className="scroll-mt-8 space-y-8">
        <Reveal from="left">
          <h2 className="text-3xl font-semibold tracking-tight">
            Trois étapes, aucun réglage compliqué
          </h2>
        </Reveal>
        <ol className="grid gap-8 md:grid-cols-3">
          {steps.map((step, index) => (
            <li key={step.title}>
              <Reveal delay={stepDelays[index]}>
                <span
                  className="mb-3.5 flex size-8 items-center justify-center rounded-lg border text-sm font-medium"
                  aria-hidden
                >
                  {index + 1}
                </span>
                <h3 className="font-semibold">{step.title}</h3>
                <p className="mt-1 text-sm text-muted-foreground">{step.text}</p>
              </Reveal>
            </li>
          ))}
        </ol>
      </section>

      <section id="metriques" className="scroll-mt-8 space-y-6">
        <Reveal from="right">
          <h2 className="text-3xl font-semibold tracking-tight">
            Les 5 métriques DORA, expliquées simplement
          </h2>
        </Reveal>
        <MetricExplanations />
      </section>

      <Reveal className="flex flex-col items-start justify-between gap-5 sm:flex-row sm:items-center">
        <h2 className="text-3xl font-semibold tracking-tight">Commencez avec un seul lien</h2>
        <Actions />
      </Reveal>
    </div>
  )
}
