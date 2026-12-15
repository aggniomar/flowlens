import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useNavigate } from 'react-router'
import { ApiError } from '@/api/client'
import type { RepositoryDetection } from '@/api/types'
import { FormField } from '@/components/form/FormField'
import { Alert } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { projectsQueryKey } from './projectsApi'
import { credentialsQueryKey, repositoryApi } from './repositoryApi'
import { TokenGuide } from './TokenGuide'

const newToken = 'new'

/**
 * Step 3 and the final button (EF-20 to EF-24, EF-27). A public repository is added directly; a private one needs a
 * new token or a token already saved for the same host. The server checks access before saving anything.
 */
export function AddRepositoryPanel({
  projectId,
  url,
  detection,
}: {
  projectId: string
  url: string
  detection: RepositoryDetection
}) {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [token, setToken] = useState('')
  const [choice, setChoice] = useState<string>(newToken)

  const credentials = useQuery({
    queryKey: credentialsQueryKey,
    queryFn: repositoryApi.credentials,
    enabled: detection.tokenRequired,
  })
  const saved = (credentials.data ?? []).filter(
    (c) => c.host === detection.host && c.status === 'Active',
  )
  const credentialId = saved.some((c) => c.id === choice) ? choice : null

  const add = useMutation({
    mutationFn: () =>
      repositoryApi.add(projectId, {
        url,
        token: detection.tokenRequired && !credentialId ? token.trim() : null,
        credentialId,
      }),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: projectsQueryKey })
      await queryClient.invalidateQueries({ queryKey: credentialsQueryKey })
      navigate(`/projects/${projectId}`)
    },
  })

  const error = add.error instanceof ApiError ? add.error : null
  const tokenError = error?.code === 'invalid-token' ? error.problem?.title : undefined
  const generalError =
    add.isError && !tokenError
      ? (error?.problem?.title ?? 'Le serveur est injoignable. Réessayez dans un instant.')
      : null
  const canSubmit = !detection.tokenRequired || credentialId !== null || token.trim().length > 0

  return (
    <form
      className="flex flex-col gap-4"
      noValidate
      onSubmit={(event) => {
        event.preventDefault()
        add.mutate()
      }}
    >
      {detection.isPublic ? (
        <Alert variant="success">Dépôt public : aucun jeton n’est nécessaire.</Alert>
      ) : (
        <>
          <p className="text-sm">
            {detection.provider} n’a pas répondu sans jeton : le dépôt est privé, ou le lien est
            faux. Fournissez un jeton d’accès en lecture.
          </p>

          {saved.length > 0 && (
            <fieldset className="flex flex-col gap-2 text-sm">
              <legend className="mb-1 font-medium">Jeton à utiliser</legend>
              {saved.map((c) => (
                <label key={c.id} className="flex items-center gap-2">
                  <input
                    type="radio"
                    name="credential"
                    value={c.id}
                    checked={choice === c.id}
                    onChange={() => setChoice(c.id)}
                  />
                  Jeton enregistré pour {c.host} ({c.externalLogin})
                </label>
              ))}
              <label className="flex items-center gap-2">
                <input
                  type="radio"
                  name="credential"
                  value={newToken}
                  checked={credentialId === null}
                  onChange={() => setChoice(newToken)}
                />
                Coller un nouveau jeton
              </label>
            </fieldset>
          )}

          {credentialId === null && (
            <>
              <FormField id="token" label="Jeton d’accès" error={tokenError}>
                <Input
                  id="token"
                  type="password"
                  autoComplete="off"
                  value={token}
                  onChange={(event) => setToken(event.target.value)}
                  aria-invalid={tokenError ? true : undefined}
                />
              </FormField>
              <TokenGuide detection={detection} />
            </>
          )}
        </>
      )}

      {generalError && <Alert variant="error">{generalError}</Alert>}

      <Button type="submit" className="self-start" disabled={!canSubmit || add.isPending}>
        {add.isPending ? 'Vérification…' : 'Ajouter le dépôt et lancer l’analyse'}
      </Button>
    </form>
  )
}
