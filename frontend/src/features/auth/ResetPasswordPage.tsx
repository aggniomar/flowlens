import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link, useSearchParams } from 'react-router'
import { applyServerErrors } from '@/components/form/applyServerErrors'
import { FormField } from '@/components/form/FormField'
import { Alert } from '@/components/ui/alert'
import { Button, buttonVariants } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { authApi } from './authApi'
import { AuthCard } from './AuthCard'
import { resetPasswordSchema, type ResetPasswordForm } from './schemas'

/** Target of the link in the reset e-mail: /reset-password?userId=...&token=... */
export function ResetPasswordPage() {
  const [params] = useSearchParams()
  const userId = params.get('userId')
  const token = params.get('token')
  const [done, setDone] = useState(false)
  const [formError, setFormError] = useState<string | null>(null)
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<ResetPasswordForm>({
    resolver: zodResolver(resetPasswordSchema),
    defaultValues: { newPassword: '', confirmPassword: '' },
  })

  if (!userId || !token) {
    return (
      <AuthCard title="Nouveau mot de passe">
        <Alert variant="error">Ce lien est invalide ou a expiré.</Alert>
      </AuthCard>
    )
  }

  const onSubmit = handleSubmit(async ({ newPassword, confirmPassword }) => {
    setFormError(null)
    try {
      await authApi.resetPassword(userId, token, newPassword, confirmPassword)
      setDone(true)
    } catch (error) {
      setFormError(applyServerErrors(error, setError))
    }
  })

  return (
    <AuthCard title="Nouveau mot de passe">
      {done ? (
        <div className="flex flex-col gap-4">
          <Alert variant="success">Votre mot de passe a été modifié.</Alert>
          <Link to="/login" className={buttonVariants()}>
            Se connecter
          </Link>
        </div>
      ) : (
        <form onSubmit={onSubmit} noValidate className="flex flex-col gap-4">
          {formError && (
            <Alert variant="error">
              {formError}{' '}
              <Link to="/forgot-password" className="underline">
                Demander un nouveau lien
              </Link>
            </Alert>
          )}
          <FormField
            id="newPassword"
            label="Nouveau mot de passe"
            error={errors.newPassword?.message}
          >
            <Input
              id="newPassword"
              type="password"
              autoComplete="new-password"
              {...register('newPassword')}
            />
          </FormField>
          <FormField id="confirmPassword" label="Confirmer" error={errors.confirmPassword?.message}>
            <Input
              id="confirmPassword"
              type="password"
              autoComplete="new-password"
              {...register('confirmPassword')}
            />
          </FormField>
          <Button type="submit" disabled={isSubmitting}>
            {isSubmitting ? 'Enregistrement…' : 'Enregistrer'}
          </Button>
        </form>
      )}
    </AuthCard>
  )
}
