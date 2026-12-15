import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { FormProvider, useForm } from 'react-hook-form'
import { useNavigate } from 'react-router'
import { applyServerErrors } from '@/components/form/applyServerErrors'
import { Alert } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { CompanyFields } from '@/features/auth/CompanyFields'
import { PersonalFields } from '@/features/auth/PersonalFields'
import {
  fromCompanyDto,
  profileSchema,
  toCompanyDto,
  type ProfileForm,
} from '@/features/auth/schemas'
import { useAuth } from '@/features/auth/useAuth'
import { profileApi } from './profileApi'

/** Personal and company information (EF-11) and account deletion (EF-12). */
export function ProfilePage() {
  const { user, setUser, logout } = useAuth()
  const navigate = useNavigate()
  const [message, setMessage] = useState<{ variant: 'success' | 'error'; text: string } | null>(
    null,
  )
  const form = useForm<ProfileForm>({
    resolver: zodResolver(profileSchema),
    defaultValues: user
      ? {
          firstName: user.firstName,
          lastName: user.lastName,
          phone: user.phone,
          jobTitle: user.jobTitle,
          company: fromCompanyDto(user.company),
        }
      : undefined,
  })

  if (!user) {
    return null
  }

  const onSubmit = form.handleSubmit(async (values) => {
    setMessage(null)
    try {
      const updated = await profileApi.update({ ...values, company: toCompanyDto(values.company) })
      setUser(updated)
      setMessage({ variant: 'success', text: 'Profil enregistré.' })
    } catch (error) {
      const text = applyServerErrors(error, form.setError)
      if (text) {
        setMessage({ variant: 'error', text })
      }
    }
  })

  const deleteAccount = async () => {
    if (!window.confirm('Supprimer définitivement votre compte et toutes vos données ?')) {
      return
    }
    await profileApi.delete()
    await logout()
    navigate('/', { replace: true })
  }

  return (
    <section className="mx-auto flex max-w-3xl flex-col gap-8">
      <div>
        <h1 className="text-2xl font-semibold">Profil</h1>
        <p className="text-sm text-muted-foreground">{user.email}</p>
      </div>

      <FormProvider {...form}>
        <form onSubmit={onSubmit} noValidate className="flex flex-col gap-8">
          {message && <Alert variant={message.variant}>{message.text}</Alert>}
          <fieldset className="grid gap-4 sm:grid-cols-2">
            <legend className="mb-4 text-lg font-semibold">Vos informations</legend>
            <PersonalFields />
          </fieldset>
          <fieldset className="grid gap-4 sm:grid-cols-2">
            <legend className="mb-4 text-lg font-semibold">Votre entreprise</legend>
            <CompanyFields />
          </fieldset>
          <Button type="submit" className="self-start" disabled={form.formState.isSubmitting}>
            {form.formState.isSubmitting ? 'Enregistrement…' : 'Enregistrer'}
          </Button>
        </form>
      </FormProvider>

      <div className="rounded-xl border border-destructive/40 p-6">
        <h2 className="font-semibold text-destructive">Supprimer le compte</h2>
        <p className="mt-1 text-sm text-muted-foreground">
          Vos projets, jetons et données collectées seront supprimés. Cette action est irréversible.
        </p>
        <Button variant="destructive" className="mt-4" onClick={deleteAccount}>
          Supprimer mon compte
        </Button>
      </div>
    </section>
  )
}
