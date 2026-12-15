import type { ComponentProps } from 'react'
import { cn } from '@/lib/utils'

interface AlertProps extends ComponentProps<'div'> {
  variant?: 'info' | 'success' | 'error'
}

const variants = {
  info: 'border-border bg-muted text-foreground',
  success: 'border-emerald-300 bg-emerald-50 text-emerald-900',
  error: 'border-destructive/40 bg-destructive/10 text-destructive',
}

function Alert({ className, variant = 'info', ...props }: AlertProps) {
  return (
    <div
      role={variant === 'error' ? 'alert' : 'status'}
      className={cn('rounded-lg border px-4 py-3 text-sm', variants[variant], className)}
      {...props}
    />
  )
}

export { Alert }
