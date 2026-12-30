import { zodResolver } from '@hookform/resolvers/zod'
import { useEffect, useState, type ReactNode } from 'react'
import { FormProvider, useForm } from 'react-hook-form'
import type { UserResponse } from '@/api/types'
import { applyServerErrors } from '@/components/form/applyServerErrors'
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
import { Reveal } from '@/features/home/Reveal'
import '@/features/home/home.css'
import { cn } from '@/lib/utils'
import { DeleteAccountButton } from './DeleteAccountButton'
import { ProfileCard } from './ProfileCard'
import { profileApi } from './profileApi'

const formId = 'profile-form'
const checkFields = 'Vérifiez les champs signalés en rouge.'

const toForm = (user: UserResponse): ProfileForm => ({
  firstName: user.firstName,
  lastName: user.lastName,
  phone: user.phone,
  jobTitle: user.jobTitle,
  company: fromCompanyDto(user.company),
})

function FieldsCard({ id, title, children }: { id: string; title: string; children: ReactNode }) {
  return (
    <div role="group" aria-labelledby={id} className="rounded-2xl border p-5 sm:p-6">
      <h2 id={id} className="text-lg font-semibold tracking-tight">
        {title}
      </h2>
      <div className="mt-5 grid gap-4 sm:grid-cols-2">{children}</div>
    </div>
  )
}

/** Personal and company information (EF-11) and account deletion (EF-12). */
export function ProfilePage() {
  const { user } = useAuth()
  return user && <ProfileEditor user={user} />
}

function ProfileEditor({ user }: { user: UserResponse }) {
  const { setUser } = useAuth()
  const [error, setError] = useState<string | null>(null)
  const [saved, setSaved] = useState(false)
  const form = useForm<ProfileForm>({
    resolver: zodResolver(profileSchema),
    defaultValues: toForm(user),
  })
  const { isDirty, isSubmitting } = form.formState

  // The confirmation leaves by itself.
  useEffect(() => {
    if (!saved) return
    const timer = setTimeout(() => setSaved(false), 3000)
    return () => clearTimeout(timer)
  }, [saved])

  const onSubmit = form.handleSubmit(
    async (values) => {
      setError(null)
      try {
        const updated = await profileApi.update({
          ...values,
          company: toCompanyDto(values.company),
        })
        setUser(updated)
        form.reset(toForm(updated))
        setSaved(true)
      } catch (failure) {
        setError(applyServerErrors(failure, form.setError) ?? checkFields)
      }
    },
    () => setError(checkFields),
  )

  const cancel = () => {
    form.reset()
    setError(null)
  }

  return (
    <FormProvider {...form}>
      <div className="grid gap-8 lg:grid-cols-[350px_minmax(0,1fr)] lg:gap-12">
        <Reveal from="left" className="lg:sticky lg:top-6 lg:self-start">
          <ProfileCard email={user.email} />
        </Reveal>

        <div className="flex min-w-0 flex-col gap-5">
          <Reveal>
            <h1 className="text-4xl font-semibold tracking-tight">Votre profil</h1>
            <p className="mt-2 text-muted-foreground">
              La carte se met à jour pendant que vous écrivez.
            </p>
          </Reveal>

          <form id={formId} onSubmit={onSubmit} noValidate className="flex flex-col gap-5">
            <Reveal delay={100}>
              <FieldsCard id="personal-title" title="Vos informations">
                <PersonalFields />
              </FieldsCard>
            </Reveal>
            <Reveal delay={200}>
              <FieldsCard id="company-title" title="Votre entreprise">
                <CompanyFields />
              </FieldsCard>
            </Reveal>
          </form>

          <Reveal className="flex flex-wrap items-center justify-between gap-4 rounded-2xl border p-5 sm:p-6">
            <div>
              <h2 className="font-semibold">Supprimer le compte</h2>
              <p className="mt-1 text-sm text-muted-foreground">
                Vos projets, jetons et données collectées seront supprimés. Cette action est
                irréversible.
              </p>
            </div>
            <DeleteAccountButton />
          </Reveal>

          {/* Follows the screen, then rests in the space above the footer: it hides neither the
              footer nor the last card. Its height is 0, so it leaves no gap when nothing changed. */}
          <div className="sticky bottom-20 z-10 h-0">
            <div
              inert={!isDirty && !saved}
              className={cn(
                'mx-auto flex w-fit max-w-full items-center gap-2 rounded-2xl border bg-background p-2 pl-4 text-sm shadow-xl shadow-black/10 transition-all duration-300 motion-reduce:transition-none',
                !isDirty && !saved && 'translate-y-6 opacity-0',
              )}
            >
              <p
                role="status"
                className={cn(
                  'mr-2 flex min-h-9 items-center font-medium',
                  isDirty && error && 'text-destructive',
                )}
              >
                {isDirty
                  ? (error ?? 'Modifications non enregistrées')
                  : saved && 'Profil enregistré.'}
              </p>
              {isDirty && (
                <>
                  <Button variant="outline" size="lg" onClick={cancel} disabled={isSubmitting}>
                    Annuler
                  </Button>
                  <Button type="submit" form={formId} size="lg" disabled={isSubmitting}>
                    {isSubmitting ? 'Enregistrement…' : 'Enregistrer'}
                  </Button>
                </>
              )}
            </div>
          </div>
        </div>
      </div>
    </FormProvider>
  )
}
