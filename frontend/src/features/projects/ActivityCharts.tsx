import {
  Bar,
  BarChart,
  CartesianGrid,
  Legend,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts'
import type { HeatmapCell, TimeseriesPoint } from '@/api/types'
import { cn } from '@/lib/utils'

const weekLabel = (weekStart: string) =>
  new Date(weekStart).toLocaleDateString('fr-FR', {
    day: '2-digit',
    month: '2-digit',
    timeZone: 'UTC',
  })

/** The theme's chart colours are greys: commits get a real blue so bars and the heatmap read at a glance. */
const commitColor = '#2563eb'

const axis = { fontSize: 12, fill: 'var(--muted-foreground)' }

function ChartCard({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <figure className="flex flex-col gap-3 rounded-xl border p-4">
      <figcaption className="text-sm font-medium">{title}</figcaption>
      {children}
    </figure>
  )
}

/** Commits per week, empty weeks included. */
export function CommitsPerWeekChart({ points }: { points: TimeseriesPoint[] }) {
  return (
    <ChartCard title="Commits par semaine">
      <ResponsiveContainer width="100%" height={220}>
        <BarChart data={points} margin={{ left: -20 }}>
          <CartesianGrid vertical={false} stroke="var(--border)" />
          <XAxis dataKey="weekStart" tickFormatter={weekLabel} tick={axis} tickLine={false} />
          <YAxis allowDecimals={false} tick={axis} tickLine={false} axisLine={false} />
          <Tooltip labelFormatter={(value) => `Semaine du ${weekLabel(String(value))}`} />
          <Bar dataKey="commits" name="Commits" fill={commitColor} radius={[4, 4, 0, 0]} />
        </BarChart>
      </ResponsiveContainer>
    </ChartCard>
  )
}

/** Lines added and deleted per week (churn). */
export function ChurnChart({ points }: { points: TimeseriesPoint[] }) {
  return (
    <ChartCard title="Lignes ajoutées et supprimées">
      <ResponsiveContainer width="100%" height={220}>
        <BarChart data={points} margin={{ left: -10 }}>
          <CartesianGrid vertical={false} stroke="var(--border)" />
          <XAxis dataKey="weekStart" tickFormatter={weekLabel} tick={axis} tickLine={false} />
          <YAxis tick={axis} tickLine={false} axisLine={false} />
          <Tooltip labelFormatter={(value) => `Semaine du ${weekLabel(String(value))}`} />
          <Legend wrapperStyle={{ fontSize: 12 }} />
          <Bar dataKey="additions" name="Ajoutées" fill="#16a34a" radius={[4, 4, 0, 0]} />
          <Bar dataKey="deletions" name="Supprimées" fill="#dc2626" radius={[4, 4, 0, 0]} />
        </BarChart>
      </ResponsiveContainer>
    </ChartCard>
  )
}

const days = ['Lun', 'Mar', 'Mer', 'Jeu', 'Ven', 'Sam', 'Dim']
const hours = Array.from({ length: 24 }, (_, hour) => hour)

/** When the team commits: 7 days × 24 hours, darker = more commits. */
export function CommitHeatmap({ cells }: { cells: HeatmapCell[] }) {
  const counts = new Map(cells.map((c) => [`${c.dayOfWeek}-${c.hour}`, c.count]))
  const max = Math.max(1, ...cells.map((c) => c.count))
  return (
    <ChartCard title="Quand l’équipe commit (votre heure locale)">
      <div className="overflow-x-auto">
        <div className="grid min-w-[560px] grid-cols-[2.5rem_repeat(24,minmax(0,1fr))] gap-0.5 text-[10px] text-muted-foreground">
          <span />
          {hours.map((hour) => (
            <span key={hour} className="text-center">
              {hour % 3 === 0 ? hour : ''}
            </span>
          ))}
          {days.map((label, day) => (
            <div key={label} className="contents">
              <span className="self-center">{label}</span>
              {hours.map((hour) => {
                const count = counts.get(`${day}-${hour}`) ?? 0
                return (
                  <div
                    key={hour}
                    title={`${label} ${hour} h : ${count} commit${count > 1 ? 's' : ''}`}
                    className={cn('h-5 rounded-sm', count === 0 && 'bg-muted')}
                    style={
                      count > 0
                        ? {
                            backgroundColor: commitColor,
                            opacity: Math.max(0.15, count / max),
                          }
                        : undefined
                    }
                  />
                )
              })}
            </div>
          ))}
        </div>
      </div>
    </ChartCard>
  )
}
