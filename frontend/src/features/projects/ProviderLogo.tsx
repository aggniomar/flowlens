import type { GitProvider } from '@/api/types'
import { cn } from '@/lib/utils'

const logos: Record<GitProvider, { color: string; viewBox: string; path: string }> = {
  GitHub: {
    color: 'bg-[#181717]',
    viewBox: '0 0 16 16',
    path: 'M8 0C3.58 0 0 3.58 0 8c0 3.54 2.29 6.53 5.47 7.59.4.07.55-.17.55-.38 0-.19-.01-.82-.01-1.49-2.01.37-2.53-.49-2.69-.94-.09-.23-.48-.94-.82-1.13-.28-.15-.68-.52-.01-.53.63-.01 1.08.58 1.23.82.72 1.21 1.87.87 2.33.66.07-.52.28-.87.51-1.07-1.78-.2-3.64-.89-3.64-3.95 0-.87.31-1.59.82-2.15-.08-.2-.36-1.02.08-2.12 0 0 .67-.21 2.2.82.64-.18 1.32-.27 2-.27s1.36.09 2 .27c1.53-1.04 2.2-.82 2.2-.82.44 1.1.16 1.92.08 2.12.51.56.82 1.27.82 2.15 0 3.07-1.87 3.75-3.65 3.95.29.25.54.73.54 1.48 0 1.07-.01 1.93-.01 2.2 0 .21.15.46.55.38A8.01 8.01 0 0 0 16 8c0-4.42-3.58-8-8-8z',
  },
  GitLab: {
    color: 'bg-[#FC6D26]',
    viewBox: '0 0 24 24',
    path: 'M4.845.904c-.435 0-.82.28-.955.692C2.639 5.449 1.246 9.728.07 13.335a1.437 1.437 0 00.522 1.607l11.071 8.045c.2.145.472.144.67-.004l11.073-8.04a1.436 1.436 0 00.522-1.61c-1.285-3.942-2.683-8.256-3.817-11.746a1.004 1.004 0 00-.957-.684.987.987 0 00-.949.69l-2.405 7.408H8.203l-2.41-7.408a.987.987 0 00-.942-.69h-.006z',
  },
  Bitbucket: {
    color: 'bg-[#0052CC]',
    viewBox: '0 0 24 24',
    path: 'M.778 1.213a.768.768 0 00-.768.892l3.263 19.81c.084.5.515.868 1.022.873H19.95a.772.772 0 00.77-.646l3.27-20.03a.768.768 0 00-.768-.891zM14.52 15.53H9.522L8.17 8.466h7.561z',
  },
}

/** A provider's logo on a square of its brand colour. */
export function ProviderLogo({
  provider,
  className,
}: {
  provider: GitProvider
  className?: string
}) {
  const { color, viewBox, path } = logos[provider]
  return (
    <span
      className={cn(
        'flex size-15 shrink-0 items-center justify-center rounded-2xl text-white shadow-lg shadow-black/10',
        color,
        className,
      )}
    >
      <svg viewBox={viewBox} className="size-[47%] fill-current" aria-hidden>
        <path d={path} />
      </svg>
    </span>
  )
}
