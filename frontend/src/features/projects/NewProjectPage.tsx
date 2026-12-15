import { zodResolver } from '@hookform/resolvers/zod'
import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link, useNavigate } from 'react-router'
import { ApiError } from '@/api/client'
import { applyServerErrors } from '@/components/form/applyServerErrors'
import { FormField } from '@/components/form/FormField'
import { Alert } from '@/components/ui/alert'
import { Button, buttonVariants } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Textarea } from '@/components/ui/textarea'
import { projectsApi, projectsQueryKey } from './projectsApi'
import { projectSchema, type ProjectForm } from './schemas'

const steps = ['Nom et description', 'Lien du dépôt']

/** "Nouveau projet" wizard, step 1 (EF-14). Step 2 (repository link) comes in Phase 2.2. */
export function NewProjectPage() {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [error, setError] = useState<string | null>(null)
  const form = useForm<ProjectForm>({
    resolver: zodResolver(projectSchema),
    defaultValues: { name: '', description: '' },
  })
  const {
    register,
    formState: { errors, isSubmitting },
  } = form

  const onSubmit = form.handleSubmit(async (values) => {
    setError(null)
    try {
      const project = await projectsApi.create({
        name: values.name,
        description: values.description || null,
      })
      await queryClient.invalidateQueries({ queryKey: projectsQueryKey })
      navigate(`/projects/${project.id}`)
    } catch (caught) {
      if (caught instanceof ApiError && caught.code === 'project-name-taken') {
        form.setError('name', { type: 'server', message: caught.problem?.title })
        return
      }
      setError(applyServerErrors(caught, form.setError))
    }
  })

  return (
    <section className="mx-auto flex max-w-xl flex-col gap-6">
      <div>
        <h1 className="text-2xl font-semibold">Nouveau projet</h1>
        <ol className="mt-3 flex gap-4 text-sm" aria-label="Étapes">
          {steps.map((label, index) => (
            <li
              key={label}
              aria-current={index === 0 ? 'step' : undefined}
              className={index === 0 ? 'font-medium' : 'text-muted-foreground'}
            >
              {index + 1}. {label}
            </li>
          ))}
        </ol>
      </div>

      <form onSubmit={onSubmit} noValidate className="flex flex-col gap-4">
        {error && <Alert variant="error">{error}</Alert>}
        <FormField id="name" label="Nom du projet" error={errors.name?.message}>
          <Input id="name" aria-invalid={errors.name ? true : undefined} {...register('name')} />
        </FormField>
        <FormField
          id="description"
          label="Description"
          optional
          error={errors.description?.message}
        >
          <Textarea
            id="description"
            aria-invalid={errors.description ? true : undefined}
            {...register('description')}
          />
        </FormField>
        <div className="flex gap-3">
          <Button type="submit" disabled={isSubmitting}>
            {isSubmitting ? 'Création…' : 'Créer le projet'}
          </Button>
          <Link to="/projects" className={buttonVariants({ variant: 'outline' })}>
            Annuler
          </Link>
        </div>
      </form>
    </section>
  )
}
