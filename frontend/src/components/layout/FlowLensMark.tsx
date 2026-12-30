/** The FlowLens icon: a lens over a small chart. Same drawing as public/favicon.svg. */
export function FlowLensMark({ className }: { className?: string }) {
  return (
    <svg viewBox="0 0 32 32" className={className} aria-hidden>
      <rect width="32" height="32" rx="8" className="fill-primary" />
      <g className="fill-none stroke-primary-foreground" strokeLinecap="round">
        <circle cx="14.5" cy="14.5" r="7.5" strokeWidth="2.4" />
        <path d="M20.2 20.2 25 25" strokeWidth="2.6" />
        <path d="M11.5 16.5v-2M14.5 16.5V12M17.5 16.5v-3" strokeWidth="1.9" />
      </g>
    </svg>
  )
}
