import { useFormContext } from 'react-hook-form'
import { FormField } from '@/components/form/FormField'
import { Input } from '@/components/ui/input'
import type { ProfileForm } from './schemas'

/** "Vos informations" fields shared by the registration and profile forms. */
export function PersonalFields() {
  const {
    register,
    formState: { errors },
  } = useFormContext<ProfileForm>()

  const field = (
    name: keyof Omit<ProfileForm, 'company'>,
    label: string,
    type = 'text',
    autoComplete?: string,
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
    <>
      {field('firstName', 'Prénom', 'text', 'given-name')}
      {field('lastName', 'Nom', 'text', 'family-name')}
      {field('phone', 'Téléphone', 'tel', 'tel')}
      {field('jobTitle', 'Poste', 'text', 'organization-title')}
    </>
  )
}
