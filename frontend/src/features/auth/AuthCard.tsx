import type { ReactNode } from 'react'

interface AuthCardProps {
  title: string
  description?: ReactNode
  children: ReactNode
  wide?: boolean
}

/** Centered card used by every authentication page. */
export function AuthCard({ title, description, children, wide }: AuthCardProps) {
  return (
    <div className={`mx-auto w-full ${wide ? 'max-w-3xl' : 'max-w-md'}`}>
      <div className="rounded-xl border bg-card p-6 shadow-sm sm:p-8">
        <h1 className="text-2xl font-semibold">{title}</h1>
        {description && <p className="mt-2 text-sm text-muted-foreground">{description}</p>}
        <div className="mt-6">{children}</div>
      </div>
    </div>
  )
}
