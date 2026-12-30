import type { UseFormReturn } from 'react-hook-form'
import { FormField } from '@/components/form/FormField'
import { Input } from '@/components/ui/input'
import { Textarea } from '@/components/ui/textarea'
import type { ProjectForm } from './schemas'

/** Name and description, shared by "Nouveau projet" and "Modifier". */
export function ProjectFields({ form }: { form: UseFormReturn<ProjectForm> }) {
  const {
    register,
    formState: { errors },
  } = form

  return (
    <>
      <FormField id="name" label="Nom du projet" error={errors.name?.message}>
        <Input id="name" aria-invalid={errors.name ? true : undefined} {...register('name')} />
      </FormField>
      <FormField id="description" label="Description" optional error={errors.description?.message}>
        <Textarea
          id="description"
          aria-invalid={errors.description ? true : undefined}
          {...register('description')}
        />
      </FormField>
    </>
  )
}
