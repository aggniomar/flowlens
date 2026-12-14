import type { FieldValues, Path, UseFormSetError } from 'react-hook-form'
import { ApiError } from '@/api/client'

/**
 * Copies the field errors of a validation Problem Details onto the form.
 * Returns the message to show at the top of the form (null when every error went to a field).
 */
export function applyServerErrors<T extends FieldValues>(
  error: unknown,
  setError: UseFormSetError<T>,
): string | null {
  if (!(error instanceof ApiError)) {
    return 'Le serveur est injoignable. Réessayez dans un instant.'
  }

  const fieldErrors = error.problem?.errors
  if (error.status === 400 && fieldErrors) {
    for (const [field, messages] of Object.entries(fieldErrors)) {
      setError(field as Path<T>, { type: 'server', message: messages[0] })
    }
    return null
  }

  return error.problem?.title ?? 'Une erreur est survenue. Réessayez.'
}
