import { apiFetch } from '@/api/client'
import type {
  ActivityMetricsResponse,
  DoraMetric,
  DoraMetricsResponse,
  TimeseriesResponse,
} from '@/api/types'

export type PeriodPreset = '7' | '30' | '90' | 'all' | 'custom'

/** The period of the dashboard (EF-39). `from` and `to` (yyyy-mm-dd) only count for a custom period. */
export interface Period {
  preset: PeriodPreset
  from: string
  to: string
}

const day = 24 * 60 * 60 * 1000

/** The `?from=…&to=…` part of the URL; nothing for "all". A custom period covers its last day too. */
export function periodQuery(period: Period, now = new Date()): string {
  const params = new URLSearchParams()
  if (period.preset === 'custom') {
    if (period.from) params.set('from', `${period.from}T00:00:00Z`)
    if (period.to)
      params.set('to', new Date(Date.parse(`${period.to}T00:00:00Z`) + day).toISOString())
  } else if (period.preset !== 'all') {
    params.set('from', new Date(now.getTime() - Number(period.preset) * day).toISOString())
    params.set('to', now.toISOString())
  }
  const query = params.toString()
  return query ? `?${query}` : ''
}

/** The date of the last analysis is part of the key: a new analysis reloads the metrics. */
export const metricsQueryKey = (projectId: string, period: Period, lastSyncAt: string) =>
  ['metrics', projectId, period.preset, period.from, period.to, lastSyncAt] as const

/** The browser's time zone (e.g. "Africa/Casablanca"), so the heatmap shows the viewer's hours. */
export const localTimeZone = () => Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC'

export const metricsApi = {
  activity: (projectId: string, period: Period) => {
    const query = periodQuery(period)
    const timeZone = `timeZone=${encodeURIComponent(localTimeZone())}`
    return apiFetch<ActivityMetricsResponse>(
      `/projects/${projectId}/metrics/activity${query ? `${query}&` : '?'}${timeZone}`,
    )
  },
  dora: (projectId: string, period: Period) =>
    apiFetch<DoraMetricsResponse>(`/projects/${projectId}/metrics/dora${periodQuery(period)}`),
  timeseries: (projectId: string, period: Period) =>
    apiFetch<TimeseriesResponse>(`/projects/${projectId}/metrics/timeseries${periodQuery(period)}`),
}

const decimal = (value: number) => value.toLocaleString('fr-FR', { maximumFractionDigits: 1 })

/** A duration for people: "—", "< 1 h", "6 h", "3,5 j". */
export function formatHours(hours: number | null): string {
  if (hours === null) return '—'
  if (hours < 1) return '< 1 h'
  if (hours < 48) return `${decimal(hours)} h`
  return `${decimal(hours / 24)} j`
}

/** A percentage, or "—" without data. */
export function formatPercent(value: number | null): string {
  return value === null ? '—' : `${decimal(value)} %`
}

/** The value of a DORA metric. One that cannot be computed is never shown as 0 (RG-15). */
export function formatMetric({ value, unit, basis }: DoraMetric): string {
  if (value === null) return basis === 'INSUFFICIENT_DATA' ? 'Données insuffisantes' : 'N/A'
  if (unit === 'hours') return formatHours(value)
  if (unit === 'percent') return formatPercent(value)
  if (value >= 1) return `${decimal(value)} / semaine`
  // Less than one a week reads better per month: "0,038 / semaine" says little.
  const perMonth = (value * 30) / 7
  return perMonth < 0.1 ? '< 0,1 / mois' : `${decimal(perMonth)} / mois`
}

export { decimal as formatNumber }
