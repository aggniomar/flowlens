import { AlertDialog } from '@base-ui/react/alert-dialog'
import { useMutation } from '@tanstack/react-query'
import { useRef } from 'react'
import { useNavigate } from 'react-router'
import { Alert } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { dialogBackdropClasses, dialogPopupClasses } from '@/components/ui/dialog'
import { useAuth } from '@/features/auth/useAuth'
import { profileApi } from './profileApi'

/** "Supprimer mon compte" with a confirmation step (EF-12). */
export function DeleteAccountButton() {
  const { logout } = useAuth()
  const navigate = useNavigate()
  // Focused first, so that Enter pressed by mistake deletes nothing.
  const cancel = useRef<HTMLButtonElement>(null)

  const remove = useMutation({
    mutationFn: profileApi.delete,
    onSuccess: async () => {
      await logout()
      navigate('/', { replace: true })
    },
  })

  return (
    <AlertDialog.Root onOpenChange={(open) => open && remove.reset()}>
      <AlertDialog.Trigger render={<Button variant="destructive" size="lg" />}>
        Supprimer mon compte
      </AlertDialog.Trigger>
      <AlertDialog.Portal>
        <AlertDialog.Backdrop className={dialogBackdropClasses} />
        <AlertDialog.Popup className={dialogPopupClasses} initialFocus={cancel}>
          <AlertDialog.Title className="text-lg font-semibold">
            Supprimer votre compte ?
          </AlertDialog.Title>
          <AlertDialog.Description className="text-sm text-muted-foreground">
            Vos projets, vos jetons et toutes les données collectées seront effacés. Cette action
            est définitive.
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
