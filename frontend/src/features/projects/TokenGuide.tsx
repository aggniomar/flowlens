import { ExternalLink } from 'lucide-react'
import type { RepositoryDetection } from '@/api/types'

interface Guide {
  url: string
  steps: string[]
  permissions: string[]
  webhook: string
}

/** How to create a read-only token for each provider, and which rights to tick (EF-20). */
function guideFor({ provider, host }: RepositoryDetection): Guide {
  switch (provider) {
    case 'GitHub':
      return {
        url: `https://${host}/settings/personal-access-tokens/new`,
        steps: [
          'Créez un « Fine-grained token », nommé par exemple FlowLens, avec une date d’expiration.',
          'Dans « Repository access », choisissez « Only select repositories » puis ce dépôt.',
          'Dans « Repository permissions », mettez en lecture seule (Read-only) :',
        ],
        permissions: ['Contents', 'Metadata', 'Pull requests', 'Actions', 'Deployments', 'Issues'],
        webhook: 'Webhooks : Read and write (facultatif, pour les mises à jour en temps réel).',
      }
    case 'GitLab':
      return {
        url: `https://${host}/-/user_settings/personal_access_tokens`,
        steps: [
          'Cliquez sur « Add new token », nommez-le FlowLens et choisissez une date d’expiration.',
          'Cochez le droit (scope) :',
        ],
        permissions: ['read_api'],
        webhook:
          'api au lieu de read_api (facultatif, pour les mises à jour en temps réel ; rôle Maintainer requis).',
      }
    case 'Bitbucket':
      return {
        url: 'https://id.atlassian.com/manage-profile/security/api-tokens',
        steps: [
          'Créez un jeton d’API « avec des droits » (scopes) pour l’application Bitbucket.',
          'Accordez la lecture sur :',
        ],
        permissions: ['Repositories', 'Pull requests', 'Pipelines', 'Issues'],
        webhook: 'Webhooks en écriture (facultatif, pour les mises à jour en temps réel).',
      }
  }
}

export function TokenGuide({ detection }: { detection: RepositoryDetection }) {
  const guide = guideFor(detection)

  return (
    <div className="rounded-lg bg-muted/50 p-4 text-sm">
      <p className="font-medium">Créer un jeton {detection.provider} en lecture seule</p>
      <ol className="mt-2 list-decimal space-y-1 pl-5">
        <li>
          Ouvrez{' '}
          <a
            href={guide.url}
            target="_blank"
            rel="noreferrer"
            className="inline-flex items-center gap-1 underline"
          >
            la page de création de jeton <ExternalLink className="size-3" aria-hidden />
          </a>
          .
        </li>
        {guide.steps.map((step) => (
          <li key={step}>{step}</li>
        ))}
      </ol>
      <ul className="mt-2 flex flex-wrap gap-2" aria-label="Droits à cocher">
        {guide.permissions.map((permission) => (
          <li
            key={permission}
            className="rounded-md border bg-background px-2 py-0.5 font-mono text-xs"
          >
            {permission}
          </li>
        ))}
      </ul>
      <p className="mt-2 text-muted-foreground">{guide.webhook}</p>
      <p className="mt-2 text-muted-foreground">
        Le jeton est vérifié puis stocké chiffré ; il n’est jamais réaffiché.
      </p>
    </div>
  )
}
