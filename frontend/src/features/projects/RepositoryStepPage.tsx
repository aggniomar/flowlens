import { useQuery } from '@tanstack/react-query'
import { Globe, Lock } from 'lucide-react'
import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { ApiError } from '@/api/client'
import { FormField } from '@/components/form/FormField'
import { Alert } from '@/components/ui/alert'
import { Button, buttonVariants } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { ProviderBadge } from './ProviderBadge'
import { repositoryApi } from './repositoryApi'
import { TokenGuide } from './TokenGuide'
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
 * (provider, public or private). A private repository shows step 3: the token field and a guide.
 * Saving the repository and starting the analysis come with Phase 2.3.
 */
export function RepositoryStepPage() {
  const { id = '' } = useParams()
  const [url, setUrl] = useState('')
  const [token, setToken] = useState('')
  const link = useDebouncedValue(url.trim())

  const detection = useQuery({
    queryKey: ['repository-detection', id, link],
    queryFn: () => repositoryApi.detect(id, link),
    enabled: link.length > 0,
    retry: false,
    staleTime: 60_000,
  })
  const result = detection.data
  const isChecking = url.trim().length > 0 && (url.trim() !== link || detection.isFetching)

  return (
    <section className="mx-auto flex max-w-xl flex-col gap-6">
      <div>
        <h1 className="text-2xl font-semibold">Nouveau projet</h1>
        <WizardSteps current={result?.tokenRequired ? 2 : 1} />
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

          {result.isPublic ? (
            <Alert variant="success">Dépôt public : aucun jeton n’est nécessaire.</Alert>
          ) : (
            <>
              <p className="text-sm">
                {result.provider} n’a pas répondu sans jeton : le dépôt est privé, ou le lien est
                faux. Fournissez un jeton d’accès en lecture.
              </p>
              <FormField id="token" label="Jeton d’accès">
                <Input
                  id="token"
                  type="password"
                  autoComplete="off"
                  value={token}
                  onChange={(event) => setToken(event.target.value)}
                />
              </FormField>
              <TokenGuide detection={result} />
            </>
          )}

          <div className="flex flex-wrap items-center gap-3">
            <Button disabled title="Disponible avec l’étape 2.3">
              Ajouter le dépôt et lancer l’analyse
            </Button>
            <span className="text-xs text-muted-foreground">Bientôt disponible.</span>
          </div>
        </div>
      )}

      <Link to={`/projects/${id}`} className={buttonVariants({ variant: 'outline' })}>
        Terminer plus tard
      </Link>
    </section>
  )
}
