import type { ProjectStatus } from '@/api/types'

/** French labels and badge colours of the project states (EF-16). */
export const projectStatusLabels: Record<ProjectStatus, string> = {
  Empty: 'Vide',
  Analyzing: 'En analyse',
  Ready: 'Prêt',
  Failed: 'Erreur',
  AccessLost: 'Accès perdu',
}

export const projectStatusClasses: Record<ProjectStatus, string> = {
  Empty: 'bg-muted text-muted-foreground',
  Analyzing: 'bg-blue-100 text-blue-800 dark:bg-blue-950 dark:text-blue-200',
  Ready: 'bg-green-100 text-green-800 dark:bg-green-950 dark:text-green-200',
  Failed: 'bg-red-100 text-red-800 dark:bg-red-950 dark:text-red-200',
  AccessLost: 'bg-amber-100 text-amber-800 dark:bg-amber-950 dark:text-amber-200',
}
