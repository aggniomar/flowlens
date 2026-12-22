import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Alert } from '@/components/ui/alert'
import { ChurnChart, CommitHeatmap, CommitsPerWeekChart } from './ActivityCharts'
import { KpiCard } from './KpiCard'
import {
  formatHours,
  formatNumber,
  formatPercent,
  metricsApi,
  metricsQueryKey,
  type Period,
} from './metricsApi'
import { PeriodPicker } from './PeriodPicker'

function Section({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <section className="flex flex-col gap-3">
      <h2 className="text-lg font-semibold">{title}</h2>
      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">{children}</div>
    </section>
  )
}

/** The "Activité" dashboard of a project (EF-38, EF-39): KPI cards and charts for a chosen period. */
export function ProjectActivity({ projectId }: { projectId: string }) {
  const [period, setPeriod] = useState<Period>({ preset: '30', from: '', to: '' })

  const activity = useQuery({
    queryKey: [...metricsQueryKey(projectId, period), 'activity'],
    queryFn: () => metricsApi.activity(projectId, period),
  })
  const series = useQuery({
    queryKey: [...metricsQueryKey(projectId, period), 'timeseries'],
    queryFn: () => metricsApi.timeseries(projectId, period),
  })

  const k = activity.data
  return (
    <div className="flex flex-col gap-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className="text-xl font-semibold">Activité</h2>
        <PeriodPicker value={period} onChange={setPeriod} />
      </div>

      {activity.isError || series.isError ? (
        <Alert variant="error">Les indicateurs n’ont pas pu être chargés.</Alert>
      ) : !k ? (
        <p className="text-sm text-muted-foreground">Chargement des indicateurs…</p>
      ) : (
        <>
          <Section title="Commits">
            <KpiCard label="Commits" value={String(k.commits.total)} />
            <KpiCard
              label="Taille moyenne"
              value={formatNumber(k.commits.averageSize)}
              hint="lignes par commit"
            />
            <KpiCard label="Lignes ajoutées" value={formatNumber(k.commits.additions)} />
            <KpiCard label="Lignes supprimées" value={formatNumber(k.commits.deletions)} />
          </Section>

          <Section title="Contributeurs">
            <KpiCard label="Contributeurs actifs" value={String(k.contributors.active)} />
            <KpiCard
              label="Jours actifs"
              value={String(k.contributors.activeDays)}
              hint="jours avec au moins un commit"
            />
            <KpiCard
              label="Bus factor"
              value={String(k.contributors.busFactor)}
              hint="auteurs qui font 50 % des commits"
            />
            <KpiCard label="Part du plus actif" value={formatPercent(k.contributors.topShare)} />
          </Section>

          <Section title="Pull requests">
            <KpiCard
              label="Pull requests"
              value={String(k.pullRequests.opened)}
              hint={`${k.pullRequests.outcomes.merged} fusionnées · ${k.pullRequests.outcomes.closed} fermées · ${k.pullRequests.outcomes.open} en cours`}
            />
            <KpiCard label="Ouvertes en ce moment" value={String(k.pullRequests.openNow)} />
            <KpiCard
              label="Temps de cycle"
              value={formatHours(k.pullRequests.cycleTimeHours)}
              hint="médiane, de l’ouverture à la fusion"
            />
            <KpiCard
              label="Avant la 1re revue"
              value={formatHours(k.pullRequests.timeToFirstReviewHours)}
              hint="médiane"
            />
            <KpiCard
              label="Revue → fusion"
              value={formatHours(k.pullRequests.reviewToMergeHours)}
              hint="médiane"
            />
            <KpiCard
              label="Fusionnées sans revue"
              value={formatPercent(k.pullRequests.mergedWithoutReviewRate)}
            />
            <KpiCard
              label="Taille des PR"
              value={
                k.pullRequests.medianSize === null
                  ? '—'
                  : `${formatNumber(k.pullRequests.medianSize)} lignes`
              }
              hint={`S ${k.pullRequests.sizes.s} · M ${k.pullRequests.sizes.m} · L ${k.pullRequests.sizes.l} · XL ${k.pullRequests.sizes.xl}`}
            />
            <KpiCard
              label="Fermées sans fusion"
              value={String(k.pullRequests.closedWithoutMerge)}
            />
          </Section>

          <Section title="CI, tickets, releases et branches">
            <KpiCard
              label="Taux de succès CI"
              value={formatPercent(k.ci.successRate)}
              hint={`${k.ci.runs} exécutions`}
            />
            <KpiCard
              label="Durée médiane CI"
              value={
                k.ci.medianDurationMinutes === null
                  ? '—'
                  : `${formatNumber(k.ci.medianDurationMinutes)} min`
              }
            />
            <KpiCard
              label="Tickets fermés"
              value={String(k.issues.closed)}
              hint={`${k.issues.opened} créés sur la période`}
            />
            <KpiCard
              label="Délai de résolution"
              value={formatHours(k.issues.resolutionHours)}
              hint="médiane"
            />
            <KpiCard
              label="Bugs ouverts"
              value={String(k.issues.openBugs)}
              hint="tickets avec le label « bug »"
            />
            <KpiCard
              label="Releases"
              value={String(k.releases.count)}
              hint={
                k.releases.medianIntervalDays === null
                  ? undefined
                  : `une tous les ${formatNumber(k.releases.medianIntervalDays)} j`
              }
            />
            <KpiCard
              label="Branches"
              value={String(k.branches.total)}
              hint={`${k.branches.inactive} inactives depuis 30 j`}
            />
          </Section>

          {series.data && series.data.points.length > 0 && (
            <div className="grid gap-3 lg:grid-cols-2">
              <CommitsPerWeekChart points={series.data.points} />
              <ChurnChart points={series.data.points} />
            </div>
          )}
          <CommitHeatmap cells={k.commits.heatmap} />

          {k.contributors.distribution.length > 0 && (
            <section className="flex flex-col gap-3">
              <h2 className="text-lg font-semibold">Répartition par contributeur</h2>
              <table className="w-full text-sm">
                <thead className="text-left text-muted-foreground">
                  <tr>
                    <th className="py-1 font-medium">Auteur</th>
                    <th className="py-1 text-right font-medium">Commits</th>
                    <th className="py-1 text-right font-medium">Part</th>
                  </tr>
                </thead>
                <tbody>
                  {k.contributors.distribution.map((c) => (
                    <tr key={c.author} className="border-t">
                      <td className="py-1.5 break-all">{c.author}</td>
                      <td className="py-1.5 text-right tabular-nums">{c.commits}</td>
                      <td className="py-1.5 text-right tabular-nums">{formatPercent(c.share)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </section>
          )}
        </>
      )}
    </div>
  )
}
