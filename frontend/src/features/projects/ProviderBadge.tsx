import { GitBranch } from 'lucide-react'
import type { GitProvider } from '@/api/types'

const brandColors: Record<GitProvider, string> = {
  GitHub: 'bg-[#181717]',
  GitLab: 'bg-[#FC6D26]',
  Bitbucket: 'bg-[#0052CC]',
}

/** Provider mark: brand colour + name (and the host of a self-hosted instance). */
export function ProviderBadge({
  provider,
  host,
  isSelfHosted,
}: {
  provider: GitProvider
  host: string
  isSelfHosted: boolean
}) {
  return (
    <span className="inline-flex items-center gap-2 font-medium">
      <span
        className={`flex size-7 items-center justify-center rounded-md text-white ${brandColors[provider]}`}
        aria-hidden
      >
        <GitBranch className="size-4" />
      </span>
      {provider}
      {isSelfHosted && (
        <span className="text-sm font-normal text-muted-foreground">auto-hébergé ({host})</span>
      )}
    </span>
  )
}
