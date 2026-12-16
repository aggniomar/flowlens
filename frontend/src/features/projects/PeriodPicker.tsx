import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { cn } from '@/lib/utils'
import type { Period, PeriodPreset } from './metricsApi'

const presets: { value: PeriodPreset; label: string }[] = [
  { value: '7', label: '7 jours' },
  { value: '30', label: '30 jours' },
  { value: '90', label: '90 jours' },
  { value: 'all', label: 'Tout' },
  { value: 'custom', label: 'Personnalisée' },
]

/** Chooses the period of the dashboard (EF-39): a preset, or two dates. */
export function PeriodPicker({
  value,
  onChange,
}: {
  value: Period
  onChange: (period: Period) => void
}) {
  return (
    <div className="flex flex-wrap items-end gap-3">
      <div role="radiogroup" aria-label="Période" className="inline-flex rounded-lg border p-0.5">
        {presets.map((preset) => {
          const active = value.preset === preset.value
          return (
            <button
              key={preset.value}
              type="button"
              role="radio"
              aria-checked={active}
              onClick={() => onChange({ ...value, preset: preset.value })}
              className={cn(
                'rounded-md px-3 py-1 text-sm transition-colors',
                active ? 'bg-primary text-primary-foreground' : 'hover:bg-muted',
              )}
            >
              {preset.label}
            </button>
          )
        })}
      </div>
      {value.preset === 'custom' && (
        <div className="flex items-end gap-2">
          <div className="flex flex-col gap-1">
            <Label htmlFor="period-from">Du</Label>
            <Input
              id="period-from"
              type="date"
              value={value.from}
              max={value.to || undefined}
              onChange={(e) => onChange({ ...value, from: e.target.value })}
            />
          </div>
          <div className="flex flex-col gap-1">
            <Label htmlFor="period-to">Au</Label>
            <Input
              id="period-to"
              type="date"
              value={value.to}
              min={value.from || undefined}
              onChange={(e) => onChange({ ...value, to: e.target.value })}
            />
          </div>
        </div>
      )}
    </div>
  )
}
