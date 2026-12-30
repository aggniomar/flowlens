import { Dialog } from '@base-ui/react/dialog'
import { zodResolver } from '@hookform/resolvers/zod'
import { useQueryClient } from '@tanstack/react-query'
import { Pencil } from 'lucide-react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { ApiError } from '@/api/client'
import type { ProjectResponse } from '@/api/types'
import { applyServerErrors } from '@/components/form/applyServerErrors'
import { Alert } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { dialogBackdropClasses, dialogPopupClasses } from '@/components/ui/dialog'
import { ProjectFields } from './ProjectFields'
import { projectsApi, projectsQueryKey } from './projectsApi'
import { projectSchema, type ProjectForm } from './schemas'

/** "Modifier" (EF-15): the name and the description, in a pop-up window. */
export function EditProjectButton({
  project,
  size = 'default',
}: {
  project: ProjectResponse
  size?: 'default' | 'sm'
}) {
  const [open, setOpen] = useState(false)

  return (
    <Dialog.Root open={open} onOpenChange={setOpen}>
      <Dialog.Trigger
        render={
          <Button variant="outline" size={size} aria-label={`Modifier « ${project.name} »`} />
        }
      >
        <Pencil aria-hidden />
        Modifier
      </Dialog.Trigger>
      <Dialog.Portal>
        <Dialog.Backdrop className={dialogBackdropClasses} />
        <Dialog.Popup className={dialogPopupClasses}>
          <Dialog.Title className="text-lg font-semibold">Modifier le projet</Dialog.Title>
          <EditProjectForm project={project} onSaved={() => setOpen(false)} />
        </Dialog.Popup>
      </Dialog.Portal>
    </Dialog.Root>
  )
}

/** Mounted each time the window opens, so it always starts from the saved values. */
function EditProjectForm({ project, onSaved }: { project: ProjectResponse; onSaved: () => void }) {
  const queryClient = useQueryClient()
  const [error, setError] = useState<string | null>(null)
  const form = useForm<ProjectForm>({
    resolver: zodResolver(projectSchema),
    defaultValues: { name: project.name, description: project.description ?? '' },
  })
  const { isSubmitting } = form.formState

  const onSubmit = form.handleSubmit(async (values) => {
    setError(null)
    try {
      // An empty description clears the old one; null would leave it unchanged.
      await projectsApi.update(project.id, values)
      await queryClient.invalidateQueries({ queryKey: projectsQueryKey })
      onSaved()
    } catch (caught) {
      if (caught instanceof ApiError && caught.code === 'project-name-taken') {
        form.setError('name', { type: 'server', message: caught.problem?.title })
        return
      }
      setError(applyServerErrors(caught, form.setError))
    }
  })

  return (
    <form onSubmit={onSubmit} noValidate className="flex flex-col gap-4">
      {error && <Alert variant="error">{error}</Alert>}
      <ProjectFields form={form} />
      <div className="flex flex-wrap gap-3">
        <Button type="submit" disabled={isSubmitting}>
          {isSubmitting ? 'Enregistrement…' : 'Enregistrer'}
        </Button>
        <Dialog.Close render={<Button variant="outline" disabled={isSubmitting} />}>
          Annuler
        </Dialog.Close>
      </div>
    </form>
  )
}
