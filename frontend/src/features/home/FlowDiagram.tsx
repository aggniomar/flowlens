import type { GitProvider } from '@/api/types'
import { FlowLensMark } from '@/components/layout/FlowLensMark'
import { doraBadges } from '@/features/projects/doraMetrics'
import { ProviderLogo } from '@/features/projects/ProviderLogo'
import { Reveal } from './Reveal'
import { sampleMetrics } from './sampleMetrics'

const providers: GitProvider[] = ['GitHub', 'GitLab', 'Bitbucket']

/** The FlowLens end of the wide drawing's right-hand lines, and the middle of each metric card. */
const cardCenters = [40, 137, 235, 333, 430]

const wide = {
  lines: [
    'M64 82C190 82 180 235 262 235',
    'M64 235H262',
    ...cardCenters.map((y) => `M318 235C380 235 370 ${y} 430 ${y}`),
  ],
  bitbucketLine: 'M64 388C190 388 180 235 262 235',
}

const narrow = {
  lines: ['M50 84C50 190 160 150 160 250', 'M160 84V250', 'M160 300V340'],
  bitbucketLine: 'M270 84C270 190 160 150 160 250',
}

/** Grey lines with a dash travelling along each one. Bitbucket's line carries nothing yet. */
function Lines({ lines, bitbucketLine }: typeof wide) {
  return (
    <>
      <path d={bitbucketLine} className="stroke-border" strokeWidth="1.5" />
      {lines.map((line, index) => (
        <g key={line}>
          <path d={line} className="stroke-border" strokeWidth="1.5" />
          <path
            d={line}
            pathLength="100"
            className="flow-dash stroke-primary"
            strokeWidth="1.75"
            style={{ animationDelay: `${index * -0.8}s` }}
          />
        </g>
      ))}
    </>
  )
}

/** Sits on the middle of Bitbucket's line and hides it, so the line looks cut. */
function ComingSoon({ className }: { className: string }) {
  return (
    <span
      className={`absolute -translate-1/2 bg-background px-1 py-2.5 text-[13px] font-medium whitespace-nowrap text-muted-foreground ${className}`}
    >
      Bientôt disponible
    </span>
  )
}

function Provider({ provider, index }: { provider: GitProvider; index: number }) {
  return (
    <div
      className="floating flex w-15 flex-col items-center gap-1.5"
      style={{ animationDelay: `${index * -2}s` }}
    >
      <ProviderLogo provider={provider} />
      <span className="bg-background px-1 text-xs text-muted-foreground">{provider}</span>
    </div>
  )
}

function MetricCard({ metric }: { metric: (typeof sampleMetrics)[number] }) {
  const badge = doraBadges[metric.basis]
  return (
    <div className="rounded-xl border bg-card px-3.5 py-3">
      <p className="text-xs text-muted-foreground">{metric.label}</p>
      <p className="mt-1 flex items-center justify-between gap-2">
        <span className="text-[17px] font-semibold whitespace-nowrap">{metric.value}</span>
        <span className={`rounded-full px-2 py-0.5 text-[11px] font-medium ${badge.className}`}>
          {badge.label}
        </span>
      </p>
    </div>
  )
}

/** Repositories on one side, FlowLens in the middle, the five metrics on the other side. */
export function FlowDiagram() {
  return (
    // Decorative: the page says the same thing in text (supported providers, metrics explained).
    <div aria-hidden className="mx-auto">
      <div className="relative hidden h-[470px] w-[636px] md:block">
        <svg viewBox="0 0 636 470" className="absolute inset-0 fill-none">
          <Lines {...wide} />
        </svg>
        <ComingSoon className="top-[312px] left-[180px]" />
        {providers.map((provider, index) => (
          <Reveal
            key={provider}
            from="left"
            delay={index * 150}
            className="absolute left-5"
            style={{ top: 45 + index * 153 }}
          >
            <Provider provider={provider} index={index} />
          </Reveal>
        ))}
        <FlowLensMark className="absolute top-[203px] left-64 size-16" />
        {sampleMetrics.map((metric, index) => (
          <Reveal
            key={metric.key}
            from="right"
            delay={300 + index * 120}
            className="absolute right-0 w-[206px]"
            style={{ top: cardCenters[index] - 36 }}
          >
            <MetricCard metric={metric} />
          </Reveal>
        ))}
      </div>

      <div className="mx-auto w-80 md:hidden">
        <div className="relative h-[340px]">
          <svg viewBox="0 0 320 340" className="absolute inset-0 fill-none">
            <Lines {...narrow} />
          </svg>
          <ComingSoon className="top-[168px] left-[232px]" />
          {providers.map((provider, index) => (
            <div key={provider} className="absolute top-3" style={{ left: 20 + index * 110 }}>
              <Provider provider={provider} index={index} />
            </div>
          ))}
          <FlowLensMark className="absolute top-[244px] left-32 size-16" />
        </div>
        <div className="space-y-2.5">
          {sampleMetrics.map((metric, index) => (
            <Reveal key={metric.key} from={index % 2 ? 'right' : 'left'} delay={80}>
              <MetricCard metric={metric} />
            </Reveal>
          ))}
        </div>
      </div>
    </div>
  )
}
