import type { DoraBasis, DoraKey, DoraMetric } from '@/api/types'

/** What each DORA metric means, for its card and its "how is it computed" bubble (EF-41). */
export const doraInfo: Record<
  DoraKey,
  { label: string; direct?: string; proxy: string; limits: string }
> = {
  deploymentFrequency: {
    label: 'Fréquence de déploiement',
    direct: 'Déploiements réussis en production ÷ nombre de semaines.',
    proxy:
      'Releases publiées, ou à défaut pipelines « deploy » ou « release » réussis ÷ nombre de semaines.',
    limits: 'Le temps d’avant le premier commit du projet n’est pas compté.',
  },
  changeLeadTime: {
    label: 'Délai de livraison',
    direct:
      'Médiane du temps entre l’écriture d’un commit et le déploiement en production qui le contient.',
    proxy: 'Médiane du temps entre le premier commit d’une pull request et sa fusion.',
    limits:
      'Le premier déploiement sert de point de départ. Si une pull request est fusionnée en un seul commit (squash), le délai paraît plus court.',
  },
  changeFailureRate: {
    label: 'Taux d’échec',
    direct: 'Déploiements en échec ÷ déploiements terminés.',
    proxy: 'Pipelines en échec ÷ pipelines terminés, sur la branche par défaut.',
    limits: 'Une panne découverte après un déploiement réussi n’est pas comptée.',
  },
  failedDeploymentRecoveryTime: {
    label: 'Temps de rétablissement',
    direct: 'Médiane du temps entre un déploiement en échec et le suivant réussi.',
    proxy:
      'Médiane du temps entre un pipeline en échec et le suivant réussi, sur la branche par défaut.',
    limits: 'Plusieurs échecs à la suite comptent pour un seul incident.',
  },
  deploymentReworkRate: {
    label: 'Taux de reprise',
    proxy: 'Pull requests « revert », « hotfix » ou « fix! » ÷ pull requests fusionnées.',
    limits: 'Toujours une approximation : elle dépend des noms donnés aux pull requests.',
  },
}

export const doraLevelLabels: Record<NonNullable<DoraMetric['level']>, string> = {
  ELITE: 'Elite',
  HIGH: 'High',
  MEDIUM: 'Medium',
  LOW: 'Low',
}

/** The reliability badge (RG-16). The word is always written: the colour alone is not enough. */
export const doraBadges: Record<DoraBasis, { label: string; className: string }> = {
  DIRECT: {
    label: 'DIRECT',
    className: 'bg-green-100 text-green-800 dark:bg-green-950 dark:text-green-200',
  },
  PROXY: {
    label: 'PROXY',
    className: 'bg-blue-100 text-blue-800 dark:bg-blue-950 dark:text-blue-200',
  },
  INSUFFICIENT_DATA: {
    label: 'INSUFFISANT',
    className: 'bg-amber-100 text-amber-800 dark:bg-amber-950 dark:text-amber-200',
  },
  UNAVAILABLE: { label: 'INDISPONIBLE', className: 'bg-muted text-muted-foreground' },
}
