import { useQuery } from '@tanstack/react-query'
import { Alert } from '@/components/ui/alert'
import { DoraCard } from './DoraCard'
import { metricsApi, metricsQueryKey, type Period } from './metricsApi'

/** The five DORA metrics of a project for the chosen period (EF-37). */
export function ProjectDora({
  projectId,
  period,
  lastSyncAt,
}: {
  projectId: string
  period: Period
  lastSyncAt: string
}) {
  const dora = useQuery({
    queryKey: [...metricsQueryKey(projectId, period, lastSyncAt), 'dora'],
    queryFn: () => metricsApi.dora(projectId, period),
  })

  return (
    <section className="flex flex-col gap-3">
      <h2 className="text-xl font-semibold">Performance DORA</h2>
      {dora.isError ? (
        <Alert variant="error">Les métriques DORA n’ont pas pu être chargées.</Alert>
      ) : !dora.data ? (
        <p className="text-sm text-muted-foreground">Chargement des métriques DORA…</p>
      ) : (
        <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
          {dora.data.metrics.map((metric) => (
            <DoraCard key={metric.key} metric={metric} />
          ))}
        </div>
      )}
    </section>
  )
}
