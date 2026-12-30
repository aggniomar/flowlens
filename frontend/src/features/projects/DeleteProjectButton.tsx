import { AlertDialog } from '@base-ui/react/alert-dialog'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Trash2 } from 'lucide-react'
import { useRef } from 'react'
import { Alert } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { dialogBackdropClasses, dialogPopupClasses } from '@/components/ui/dialog'
import { projectsApi, projectsQueryKey } from './projectsApi'

/**
 * "Supprimer" with a confirmation step (EF-15). Deleting a project also deletes its repository, its
 * analyses and all collected activity; saved tokens are kept.
 */
export function DeleteProjectButton({
  projectId,
  name,
  size = 'default',
  onDeleted,
}: {
  projectId: string
  name: string
  size?: 'default' | 'sm'
  onDeleted?: () => void
}) {
  const queryClient = useQueryClient()
  // Focused first, so that Enter pressed by mistake deletes nothing.
  const cancel = useRef<HTMLButtonElement>(null)

  const remove = useMutation({
    mutationFn: () => projectsApi.delete(projectId),
    onSuccess: async () => {
      queryClient.removeQueries({ queryKey: [...projectsQueryKey, projectId] })
      await queryClient.invalidateQueries({ queryKey: projectsQueryKey })
      onDeleted?.()
    },
  })

  return (
    <AlertDialog.Root onOpenChange={(open) => open && remove.reset()}>
      <AlertDialog.Trigger
        render={<Button variant="destructive" size={size} aria-label={`Supprimer « ${name} »`} />}
      >
        <Trash2 aria-hidden />
        Supprimer
      </AlertDialog.Trigger>
      <AlertDialog.Portal>
        <AlertDialog.Backdrop className={dialogBackdropClasses} />
        <AlertDialog.Popup className={dialogPopupClasses} initialFocus={cancel}>
          <AlertDialog.Title className="text-lg font-semibold break-words">
            Supprimer « {name} » ?
          </AlertDialog.Title>
          <AlertDialog.Description className="text-sm text-muted-foreground">
            Le dépôt lié, les analyses et toutes les données collectées seront effacés. Cette action
            est définitive. Vos jetons enregistrés sont conservés.
          </AlertDialog.Description>
          {remove.isError && (
            <Alert variant="error">La suppression a échoué. Réessayez dans un instant.</Alert>
          )}
          <div className="flex flex-wrap gap-3">
            <Button
              variant="destructive"
              onClick={() => remove.mutate()}
              disabled={remove.isPending || remove.isSuccess}
            >
              {remove.isPending ? 'Suppression…' : 'Supprimer définitivement'}
            </Button>
            <AlertDialog.Close
              ref={cancel}
              render={<Button variant="outline" disabled={remove.isPending} />}
            >
              Annuler
            </AlertDialog.Close>
          </div>
        </AlertDialog.Popup>
      </AlertDialog.Portal>
    </AlertDialog.Root>
  )
}
