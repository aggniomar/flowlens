import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { FormProvider, useForm } from 'react-hook-form'
import { Link, useNavigate } from 'react-router'
import { applyServerErrors } from '@/components/form/applyServerErrors'
import { FormField } from '@/components/form/FormField'
import { Alert } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { authApi } from './authApi'
import { AuthCard } from './AuthCard'
import { CompanyFields } from './CompanyFields'
import { PersonalFields } from './PersonalFields'
import { emptyCompany, registerSchema, toCompanyDto, type RegisterForm } from './schemas'

/** Single registration form with two mandatory sections (EF-01). */
export function RegisterPage() {
  const navigate = useNavigate()
  const [formError, setFormError] = useState<string | null>(null)
  const form = useForm<RegisterForm>({
    resolver: zodResolver(registerSchema),
    defaultValues: {
      firstName: '',
      lastName: '',
      email: '',
      password: '',
      confirmPassword: '',
      phone: '',
      jobTitle: '',
      company: emptyCompany,
    },
  })
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = form

  const onSubmit = handleSubmit(async (values) => {
    setFormError(null)
    try {
      await authApi.register({
        ...values,
        email: values.email.trim(),
        company: toCompanyDto(values.company),
      })
      navigate('/check-email', { state: { email: values.email.trim() } })
    } catch (error) {
      setFormError(applyServerErrors(error, setError))
    }
  })

  const accountField = (
    name: 'email' | 'password' | 'confirmPassword',
    label: string,
    type: string,
    autoComplete: string,
  ) => (
    <FormField id={name} label={label} error={errors[name]?.message}>
      <Input
        id={name}
        type={type}
        autoComplete={autoComplete}
        aria-invalid={errors[name] ? true : undefined}
        {...register(name)}
      />
    </FormField>
  )

  return (
    <AuthCard
      wide
      title="Créer un compte"
      description="Les deux sections sont obligatoires. Un e-mail de confirmation vous sera envoyé."
    >
      <FormProvider {...form}>
        <form onSubmit={onSubmit} noValidate className="flex flex-col gap-8">
          {formError && <Alert variant="error">{formError}</Alert>}

          <fieldset className="grid gap-4 sm:grid-cols-2">
            <legend className="mb-4 text-lg font-semibold">Vos informations</legend>
            <PersonalFields />
            {accountField('email', 'E-mail', 'email', 'email')}
            <div className="hidden sm:block" />
            {accountField('password', 'Mot de passe', 'password', 'new-password')}
            {accountField(
              'confirmPassword',
              'Confirmer le mot de passe',
              'password',
              'new-password',
            )}
            <p className="text-xs text-muted-foreground sm:col-span-2">
              8 caractères minimum, avec une majuscule, une minuscule, un chiffre et un caractère
              spécial.
            </p>
          </fieldset>

          <fieldset className="grid gap-4 sm:grid-cols-2">
            <legend className="mb-4 text-lg font-semibold">Votre entreprise</legend>
            <CompanyFields />
          </fieldset>

          <div className="flex flex-col items-start gap-3 sm:flex-row sm:items-center sm:justify-between">
            <Button type="submit" size="lg" disabled={isSubmitting}>
              {isSubmitting ? 'Création…' : 'Créer mon compte'}
            </Button>
            <p className="text-sm text-muted-foreground">
              Déjà inscrit ?{' '}
              <Link to="/login" className="font-medium text-foreground underline">
                Se connecter
              </Link>
            </p>
          </div>
        </form>
      </FormProvider>
    </AuthCard>
  )
}
