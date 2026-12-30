import { useEffect, useRef, useState, type CSSProperties, type ReactNode } from 'react'
import { cn } from '@/lib/utils'

/** Shows its content with a soft slide the first time it is scrolled into view. */
export function Reveal({
  children,
  from = 'bottom',
  delay = 0,
  className,
  style,
}: {
  children: ReactNode
  from?: 'bottom' | 'left' | 'right'
  /** Milliseconds to wait, so that neighbours do not all appear together. */
  delay?: number
  className?: string
  style?: CSSProperties
}) {
  const ref = useRef<HTMLDivElement>(null)
  // A browser without IntersectionObserver shows everything straight away.
  const [shown, setShown] = useState(() => !('IntersectionObserver' in window))

  useEffect(() => {
    if (shown || !ref.current) return
    const observer = new IntersectionObserver(
      (entries) => {
        if (entries.some((entry) => entry.isIntersecting)) setShown(true)
      },
      { threshold: 0.15 },
    )
    observer.observe(ref.current)
    return () => observer.disconnect()
  }, [shown])

  return (
    <div
      ref={ref}
      data-from={from}
      data-shown={shown}
      className={cn('reveal', className)}
      style={{ ...style, transitionDelay: `${delay}ms` }}
    >
      {children}
    </div>
  )
}
