import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link, Navigate, useLocation, useNavigate } from 'react-router'
import { ApiError } from '@/api/client'
import { applyServerErrors } from '@/components/form/applyServerErrors'
import { FormField } from '@/components/form/FormField'
import { Alert } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { authApi } from './authApi'
import { AuthCard } from './AuthCard'
import { loginSchema, type LoginForm } from './schemas'
import { useAuth } from './useAuth'

export function LoginPage() {
  const { status } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const from = (location.state as { from?: string } | null)?.from ?? '/projects'
  const [formError, setFormError] = useState<string | null>(null)
  const [notConfirmedEmail, setNotConfirmedEmail] = useState<string | null>(null)
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<LoginForm>({
    resolver: zodResolver(loginSchema),
    defaultValues: { email: '', password: '' },
  })

  if (status === 'authenticated') {
    return <Navigate to={from} replace />
  }

  const onSubmit = handleSubmit(async ({ email, password }) => {
    setFormError(null)
    setNotConfirmedEmail(null)
    try {
      await authApi.login(email.trim(), password)
      navigate(from, { replace: true })
    } catch (error) {
      if (error instanceof ApiError && error.code === 'email-not-confirmed') {
        setNotConfirmedEmail(email.trim())
      }
      setFormError(applyServerErrors(error, setError))
    }
  })

  return (
    <AuthCard title="Connexion" description="Accédez à vos projets FlowLens.">
      <form onSubmit={onSubmit} noValidate className="flex flex-col gap-4">
        {formError && (
          <Alert variant="error">
            {formError}
            {notConfirmedEmail && (
              <>
                {' '}
                <Link
                  to="/check-email"
                  state={{ email: notConfirmedEmail }}
                  className="font-medium underline"
                >
                  Renvoyer le lien
                </Link>
              </>
            )}
          </Alert>
        )}
        <FormField id="email" label="E-mail" error={errors.email?.message}>
          <Input
            id="email"
            type="email"
            autoComplete="email"
            aria-invalid={errors.email ? true : undefined}
            {...register('email')}
          />
        </FormField>
        <FormField id="password" label="Mot de passe" error={errors.password?.message}>
          <Input
            id="password"
            type="password"
            autoComplete="current-password"
            aria-invalid={errors.password ? true : undefined}
            {...register('password')}
          />
        </FormField>
        <Link to="/forgot-password" className="self-end text-sm underline">
          Mot de passe oublié ?
        </Link>
        <Button type="submit" size="lg" disabled={isSubmitting}>
          {isSubmitting ? 'Connexion…' : 'Se connecter'}
        </Button>
        <p className="text-sm text-muted-foreground">
          Pas encore de compte ?{' '}
          <Link to="/register" className="font-medium text-foreground underline">
            Créer un compte
          </Link>
        </p>
      </form>
    </AuthCard>
  )
}
