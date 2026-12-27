import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link } from 'react-router'
import { z } from 'zod'
import { applyServerErrors } from '@/components/form/applyServerErrors'
import { FormField } from '@/components/form/FormField'
import { Alert } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { authApi } from './authApi'
import { AuthCard } from './AuthCard'
import { emailSchema } from './schemas'

const forgotSchema = z.object({ email: emailSchema })
type ForgotForm = z.input<typeof forgotSchema>

export function ForgotPasswordPage() {
  const [message, setMessage] = useState<string | null>(null)
  const [formError, setFormError] = useState<string | null>(null)
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<ForgotForm>({ resolver: zodResolver(forgotSchema), defaultValues: { email: '' } })

  const onSubmit = handleSubmit(async ({ email }) => {
    setFormError(null)
    try {
      setMessage((await authApi.forgotPassword(email.trim())).message)
    } catch (error) {
      setFormError(applyServerErrors(error, setError))
    }
  })

  return (
    <AuthCard
      title="Mot de passe oublié"
      description="Saisissez votre e-mail : vous recevrez un lien pour choisir un nouveau mot de passe."
    >
      {message ? (
        <div className="flex flex-col gap-4">
          <Alert variant="success">{message}</Alert>
          <p className="text-sm text-muted-foreground">
            Pensez à regarder dans vos courriers indésirables (spam) : l&apos;e-mail y arrive
            souvent.
          </p>
          <Link to="/login" className="text-sm underline">
            Retour à la connexion
          </Link>
        </div>
      ) : (
        <form onSubmit={onSubmit} noValidate className="flex flex-col gap-4">
          {formError && <Alert variant="error">{formError}</Alert>}
          <FormField id="email" label="E-mail" error={errors.email?.message}>
            <Input id="email" type="email" autoComplete="email" {...register('email')} />
          </FormField>
          <Button type="submit" disabled={isSubmitting}>
            {isSubmitting ? 'Envoi…' : 'Envoyer le lien'}
          </Button>
        </form>
      )}
    </AuthCard>
  )
}
