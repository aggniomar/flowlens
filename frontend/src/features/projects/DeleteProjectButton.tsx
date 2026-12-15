import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Trash2 } from 'lucide-react'
import { useState } from 'react'
import { useNavigate } from 'react-router'
import { Alert } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { projectsApi, projectsQueryKey } from './projectsApi'

/**
 * "Supprimer le projet" with a confirmation step (EF-15). Deleting a project also deletes its repository, its
 * analyses and all collected activity; saved tokens are kept.
 */
export function DeleteProjectButton({ projectId, name }: { projectId: string; name: string }) {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [confirming, setConfirming] = useState(false)

  const remove = useMutation({
    mutationFn: () => projectsApi.delete(projectId),
    onSuccess: async () => {
      queryClient.removeQueries({ queryKey: [...projectsQueryKey, projectId] })
      await queryClient.invalidateQueries({ queryKey: projectsQueryKey })
      navigate('/projects')
    },
  })

  if (!confirming) {
    return (
      <Button variant="destructive" className="self-start" onClick={() => setConfirming(true)}>
        <Trash2 className="size-4" aria-hidden />
        Supprimer le projet
      </Button>
    )
  }

  return (
    <div
      role="alertdialog"
      aria-labelledby="delete-project-title"
      className="flex flex-col gap-3 rounded-xl border border-destructive/40 p-5"
    >
      <p id="delete-project-title" className="font-medium">
        Supprimer « {name} » ?
      </p>
      <p className="text-sm text-muted-foreground">
        Le dépôt lié, les analyses et toutes les données collectées seront effacés. Cette action est
        définitive. Vos jetons enregistrés sont conservés.
      </p>
      {remove.isError && (
        <Alert variant="error">La suppression a échoué. Réessayez dans un instant.</Alert>
      )}
      <div className="flex flex-wrap gap-3">
        <Button variant="destructive" onClick={() => remove.mutate()} disabled={remove.isPending}>
          {remove.isPending ? 'Suppression…' : 'Supprimer définitivement'}
        </Button>
        <Button variant="outline" onClick={() => setConfirming(false)} disabled={remove.isPending}>
          Annuler
        </Button>
      </div>
    </div>
  )
}
