import { useQuery } from '@tanstack/react-query'
import { Globe, Lock } from 'lucide-react'
import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { ApiError } from '@/api/client'
import { FormField } from '@/components/form/FormField'
import { Alert } from '@/components/ui/alert'
import { buttonVariants } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { AddRepositoryPanel } from './AddRepositoryPanel'
import { ProviderBadge } from './ProviderBadge'
import { repositoryApi } from './repositoryApi'
import { useDebouncedValue } from './useDebouncedValue'
import { WizardSteps } from './WizardSteps'

function errorMessage(error: unknown) {
  if (!(error instanceof ApiError)) {
    return 'Le serveur est injoignable. Réessayez dans un instant.'
  }
  return error.problem?.errors?.url?.[0] ?? error.problem?.title ?? 'La détection a échoué.'
}

/**
 * "Nouveau projet", steps 2 and 3 (EF-18 to EF-20): the pasted link is detected as the user types
 * (provider, public or private). A private repository shows step 3: a token, new or saved.
 * Then the repository is added and its first analysis queued (`AddRepositoryPanel`).
 */
export function RepositoryStepPage() {
  const { id = '' } = useParams()
  const [url, setUrl] = useState('')
  const link = useDebouncedValue(url.trim())

  const detection = useQuery({
    queryKey: ['repository-detection', id, link],
    queryFn: () => repositoryApi.detect(id, link),
    enabled: link.length > 0,
    retry: false,
    staleTime: 60_000,
  })
  const result = detection.data
  // The link is recognised, but the API has no adapter for it yet: no token is asked for nothing.
  const comingSoon = result?.provider === 'Bitbucket'
  const isChecking = url.trim().length > 0 && (url.trim() !== link || detection.isFetching)

  return (
    <section className="mx-auto flex max-w-xl flex-col gap-6">
      <div>
        <h1 className="text-2xl font-semibold">Nouveau projet</h1>
        <WizardSteps current={result?.tokenRequired && !comingSoon ? 2 : 1} />
      </div>

      <FormField
        id="repository-url"
        label="Lien du dépôt"
        error={detection.isError && !isChecking ? errorMessage(detection.error) : undefined}
      >
        <Input
          id="repository-url"
          type="url"
          inputMode="url"
          autoComplete="off"
          spellCheck={false}
          placeholder="https://github.com/organisation/depot"
          value={url}
          onChange={(event) => setUrl(event.target.value)}
          aria-invalid={detection.isError && !isChecking ? true : undefined}
          aria-describedby="repository-url-help"
        />
      </FormField>
      <p id="repository-url-help" className="-mt-4 text-xs text-muted-foreground">
        Page web, lien de clonage HTTPS ou SSH, lien vers une branche ou un fichier : tous sont
        acceptés.
      </p>

      {isChecking && <p className="text-sm text-muted-foreground">Détection…</p>}

      {result && !isChecking && (
        <div className="flex flex-col gap-4 rounded-xl border p-5" aria-label="Dépôt détecté">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <ProviderBadge
              provider={result.provider}
              host={result.host}
              isSelfHosted={result.isSelfHosted}
            />
            {result.isPublic ? (
              <span className="inline-flex items-center gap-1 text-sm text-green-700 dark:text-green-400">
                <Globe className="size-4" aria-hidden /> Public
              </span>
            ) : (
              <span className="inline-flex items-center gap-1 text-sm text-amber-700 dark:text-amber-400">
                <Lock className="size-4" aria-hidden /> Privé ou introuvable
              </span>
            )}
          </div>
          <p className="font-mono text-sm break-all">{result.path}</p>
          {result.defaultBranch && (
            <p className="text-xs text-muted-foreground">
              Branche principale : {result.defaultBranch}
            </p>
          )}

          {comingSoon ? (
            <Alert>
              Bitbucket sera bientôt disponible. Pour l’instant, utilisez un dépôt GitHub ou GitLab.
            </Alert>
          ) : (
            <AddRepositoryPanel projectId={id} url={link} detection={result} />
          )}
        </div>
      )}

      <Link to="/projects" className={buttonVariants({ variant: 'outline' })}>
        Terminer plus tard
      </Link>
    </section>
  )
}
