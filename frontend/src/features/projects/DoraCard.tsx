import { Popover } from '@base-ui/react/popover'
import { Info } from 'lucide-react'
import type { DoraMetric } from '@/api/types'
import { cn } from '@/lib/utils'
import { doraBadges, doraInfo, doraLevelLabels } from './doraMetrics'
import { formatMetric } from './metricsApi'

function hint(metric: DoraMetric): string {
  if (metric.basis === 'UNAVAILABLE') return metric.reason ?? 'Donnée indisponible'
  if (metric.basis === 'INSUFFICIENT_DATA')
    return `${metric.events} / ${metric.required} événements`
  return `${metric.events} événement${metric.events > 1 ? 's' : ''}`
}

/** One DORA metric (EF-37, EF-40, EF-41): value, level, reliability badge and how it is computed. */
export function DoraCard({ metric }: { metric: DoraMetric }) {
  const info = doraInfo[metric.key]
  const badge = doraBadges[metric.basis]
  const measured = metric.value !== null

  return (
    <div
      role="group"
      aria-label={info.label}
      className="flex flex-col items-start gap-1 rounded-xl border p-4"
    >
      <div className="flex w-full items-center justify-between gap-2">
        <span className="text-xs text-muted-foreground">{info.label}</span>
        <Popover.Root>
          <Popover.Trigger
            aria-label={`Comment est calculé : ${info.label}`}
            className="rounded-full p-1 text-muted-foreground outline-none hover:text-foreground focus-visible:ring-3 focus-visible:ring-ring/50"
          >
            <Info className="size-4" aria-hidden />
          </Popover.Trigger>
          <Popover.Portal>
            <Popover.Positioner sideOffset={6} className="z-50">
              <Popover.Popup className="flex max-w-xs flex-col gap-2 rounded-xl border bg-background p-4 text-sm shadow-md outline-none">
                <Popover.Title className="font-semibold">{info.label}</Popover.Title>
                {info.direct && metric.basis !== 'PROXY' && (
                  <p>
                    <strong>DIRECT :</strong> {info.direct}
                  </p>
                )}
                {metric.basis !== 'DIRECT' && (
                  <p>
                    <strong>PROXY :</strong> {info.proxy}
                  </p>
                )}
                <p className="text-muted-foreground">{info.limits}</p>
              </Popover.Popup>
            </Popover.Positioner>
          </Popover.Portal>
        </Popover.Root>
      </div>
      <span className={cn('font-semibold tabular-nums', measured ? 'text-2xl' : 'text-lg')}>
        {formatMetric(metric)}
      </span>
      {metric.level && <span className="text-sm font-medium">{doraLevelLabels[metric.level]}</span>}
      <span className="text-xs text-muted-foreground">{hint(metric)}</span>
      <span
        className={cn('mt-1 rounded-full px-2 py-0.5 text-[0.7rem] font-medium', badge.className)}
      >
        {badge.label}
      </span>
    </div>
  )
}
