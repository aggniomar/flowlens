import { Accordion } from '@base-ui/react/accordion'
import { ChevronDown } from 'lucide-react'
import type { ReactNode } from 'react'
import type { DoraBasis, DoraKey } from '@/api/types'
import { doraBadges, doraInfo } from '@/features/projects/doraMetrics'
import { Reveal } from './Reveal'
import { sampleMetrics } from './sampleMetrics'

const details: Record<DoraKey, { why: string; example: string }> = {
  deploymentFrequency: {
    why: 'Livrer souvent, par petites étapes, rend chaque changement plus facile à vérifier.',
    example: '12 déploiements réussis en 4 semaines donnent 3 par semaine.',
  },
  changeLeadTime: {
    why: 'Un délai court permet d’apporter vite une nouveauté ou une correction aux utilisateurs.',
    example: 'Trois commits livrés en 2 h, 5 h et 30 h donnent 5 h : la médiane, valeur du milieu.',
  },
  changeFailureRate: {
    why: 'Il montre si les changements arrivent en production sans problème.',
    example: '2 échecs sur 25 déploiements terminés donnent 8 %.',
  },
  failedDeploymentRecoveryTime: {
    why: 'Il montre à quelle vitesse l’équipe se remet d’un déploiement raté.',
    example: 'Trois échecs réparés en 1 h, 2 h et 6 h donnent 2 h : la médiane, valeur du milieu.',
  },
  deploymentReworkRate: {
    why: 'Un taux élevé signale du temps passé à réparer plutôt qu’à avancer.',
    example: '1 correction sur 20 pull requests fusionnées donne 5 %.',
  },
}

function Badge({ basis }: { basis: DoraBasis }) {
  const { label, className } = doraBadges[basis]
  return (
    <span className={`rounded-full px-2 py-0.5 text-[11px] font-medium ${className}`}>{label}</span>
  )
}

function Detail({ title, children }: { title: string; children: ReactNode }) {
  return (
    <div className="grid gap-1 sm:grid-cols-[9rem_1fr] sm:gap-4">
      <dt className="font-medium">{title}</dt>
      <dd className="space-y-2 text-muted-foreground">{children}</dd>
    </div>
  )
}

/** The five metrics; each one opens to show what it is for and how FlowLens calculates it. */
export function MetricExplanations() {
  return (
    <div className="space-y-6">
      <Reveal className="max-w-3xl space-y-2 text-sm text-muted-foreground">
        <p>Cliquez sur une métrique pour voir comment elle est calculée.</p>
        <p>
          <Badge basis="DIRECT" /> mesurée à partir de vos vrais déploiements en production.{' '}
          <Badge basis="PROXY" /> estimée à partir des releases, pipelines ou pull requests.
        </p>
      </Reveal>
      <Accordion.Root multiple className="border-b">
        {sampleMetrics.map(({ key, label, summary }, index) => {
          const { direct, proxy, limits } = doraInfo[key]
          const { why, example } = details[key]
          return (
            <Reveal key={key} from={index % 2 ? 'right' : 'left'}>
              <Accordion.Item value={key} className="border-t">
                <Accordion.Header>
                  <Accordion.Trigger className="group flex w-full cursor-pointer items-center gap-4 rounded-lg py-4 text-left outline-none focus-visible:ring-3 focus-visible:ring-ring/50">
                    <span className="flex flex-1 flex-col justify-between gap-1 sm:flex-row sm:items-center sm:gap-6">
                      <span className="font-semibold">{label}</span>
                      <span className="text-sm font-normal text-muted-foreground">{summary}</span>
                    </span>
                    <ChevronDown
                      className="size-5 shrink-0 text-muted-foreground transition-transform duration-300 group-hover:text-foreground group-data-[panel-open]:rotate-180 motion-reduce:transition-none"
                      aria-hidden
                    />
                  </Accordion.Trigger>
                </Accordion.Header>
                <Accordion.Panel className="h-(--accordion-panel-height) overflow-hidden transition-[height] duration-300 ease-out data-[ending-style]:h-0 data-[starting-style]:h-0 motion-reduce:transition-none">
                  <dl className="mb-5 space-y-4 rounded-xl bg-muted/50 p-4 text-sm sm:p-5">
                    <Detail title="À quoi ça sert">
                      <p>{why}</p>
                    </Detail>
                    <Detail title="Calcul">
                      {direct && (
                        <p>
                          <Badge basis="DIRECT" /> {direct}
                        </p>
                      )}
                      <p>
                        <Badge basis="PROXY" /> {proxy}
                      </p>
                    </Detail>
                    <Detail title="Exemple">
                      <p>{example}</p>
                    </Detail>
                    <Detail title="À savoir">
                      <p>{limits}</p>
                    </Detail>
                  </dl>
                </Accordion.Panel>
              </Accordion.Item>
            </Reveal>
          )
        })}
      </Accordion.Root>
    </div>
  )
}
