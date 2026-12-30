import type { DoraBasis, DoraKey } from '@/api/types'
import { doraInfo } from '@/features/projects/doraMetrics'

const samples: { key: DoraKey; value: string; basis: DoraBasis; summary: string }[] = [
  {
    key: 'deploymentFrequency',
    value: '4,2 / semaine',
    basis: 'DIRECT',
    summary: 'Combien de fois vous mettez en production.',
  },
  {
    key: 'changeLeadTime',
    value: '6,5 h',
    basis: 'DIRECT',
    summary: 'Le temps entre un commit et sa mise en production.',
  },
  {
    key: 'changeFailureRate',
    value: '8 %',
    basis: 'DIRECT',
    summary: 'La part des déploiements qui échouent.',
  },
  {
    key: 'failedDeploymentRecoveryTime',
    value: '1,2 h',
    basis: 'DIRECT',
    summary: 'Le temps entre un échec et le succès suivant.',
  },
  {
    key: 'deploymentReworkRate',
    value: '5 %',
    basis: 'PROXY',
    summary: 'La part des pull requests qui corrigent une livraison.',
  },
]

/** The five DORA metrics with made-up values, only to illustrate the home page. */
export const sampleMetrics = samples.map((sample) => ({
  ...sample,
  label: doraInfo[sample.key].label,
}))
