import { FlowLensMark } from '@/components/layout/FlowLensMark'
import { doraBadges } from '@/features/projects/doraMetrics'
import { Reveal } from './Reveal'
import { sampleMetrics } from './sampleMetrics'

const weeklyCommits = [30, 46, 38, 62, 54, 78, 60, 88, 70, 96, 74, 84]

/** Milliseconds before each card appears: a mixed order looks livelier than left to right. */
const cardDelays = [200, 0, 420, 100, 310]

/** A sample project dashboard, clearly marked as an example. */
export function DashboardPreview() {
  return (
    <Reveal>
      <div
        role="img"
        aria-label="Exemple de tableau de bord FlowLens"
        className="rounded-2xl border bg-card p-4 shadow-2xl shadow-black/5 sm:p-5"
      >
        <div className="mb-4 flex items-center gap-2 text-sm">
          <FlowLensMark className="size-5" />
          <span className="font-semibold">mon-projet</span>
          <span className="ml-auto text-xs text-muted-foreground">Exemple</span>
          <span className="rounded-full bg-green-100 px-2 py-0.5 text-xs font-medium text-green-800">
            Prêt
          </span>
        </div>
        <div className="grid grid-cols-2 gap-2.5 lg:grid-cols-5">
          {sampleMetrics.map((metric, index) => {
            const badge = doraBadges[metric.basis]
            return (
              <Reveal
                key={metric.key}
                delay={cardDelays[index]}
                className="space-y-1 rounded-xl border p-3.5 last:col-span-2 lg:last:col-span-1"
              >
                <p className="text-xs text-muted-foreground">{metric.label}</p>
                <p className="text-xl font-semibold tracking-tight whitespace-nowrap">
                  {metric.value}
                </p>
                <span
                  className={`inline-block rounded-full px-2 py-0.5 text-[11px] font-medium ${badge.className}`}
                >
                  {badge.label}
                </span>
              </Reveal>
            )
          })}
        </div>
        <Reveal delay={250} className="mt-2.5 rounded-xl border p-3.5">
          <p className="text-xs text-muted-foreground">Commits par semaine</p>
          <div className="mt-3 flex h-28 items-end gap-1.5 sm:gap-2.5">
            {weeklyCommits.map((height) => (
              <div
                key={height}
                className="flex-1 rounded-t bg-[#2563eb]"
                style={{ height: `${height}%` }}
              />
            ))}
          </div>
        </Reveal>
      </div>
    </Reveal>
  )
}
