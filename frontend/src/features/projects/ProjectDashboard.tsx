import { useState } from 'react'
import type { Period } from './metricsApi'
import { PeriodPicker } from './PeriodPicker'
import { ProjectActivity } from './ProjectActivity'
import { ProjectDora } from './ProjectDora'

/** The dashboard of an analysed project: one period for the DORA metrics and the activity (EF-39). */
export function ProjectDashboard({
  projectId,
  lastSyncAt,
}: {
  projectId: string
  lastSyncAt: string
}) {
  const [period, setPeriod] = useState<Period>({ preset: '30', from: '', to: '' })

  return (
    <div className="flex flex-col gap-8">
      <PeriodPicker value={period} onChange={setPeriod} />
      <ProjectDora projectId={projectId} period={period} lastSyncAt={lastSyncAt} />
      <ProjectActivity projectId={projectId} period={period} lastSyncAt={lastSyncAt} />
    </div>
  )
}
