import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import type { RepositoryDetection } from '@/api/types'
import { RepositoryStepPage } from './RepositoryStepPage'
import { jsonResponse, renderWithProviders } from './testUtils'

const publicRepo: RepositoryDetection = {
  provider: 'GitHub',
  isSelfHosted: false,
  host: 'github.com',
  path: 'acme/app',
  url: 'https://github.com/acme/app',
  isPublic: true,
  tokenRequired: false,
  defaultBranch: 'main',
}

function renderPage() {
  renderWithProviders(
    '/projects/p1/repository',
    <RepositoryStepPage />,
    undefined,
    '/projects/:id/repository',
  )
}

describe('RepositoryStepPage', () => {
  afterEach(() => vi.restoreAllMocks())

  it('shows the provider and that no token is needed for a public repository', async () => {
    const fetchSpy = vi.spyOn(globalThis, 'fetch').mockResolvedValue(jsonResponse(publicRepo))
    renderPage()

    await userEvent.type(screen.getByLabelText('Lien du dépôt'), 'git@github.com:acme/app.git')

    expect(
      await screen.findByText('Dépôt public : aucun jeton n’est nécessaire.'),
    ).toBeInTheDocument()
    expect(screen.getByText('GitHub')).toBeInTheDocument()
    expect(screen.getByText('acme/app')).toBeInTheDocument()
    expect(screen.queryByLabelText('Jeton d’accès')).not.toBeInTheDocument()
    expect(fetchSpy).toHaveBeenCalledTimes(1)
    expect(String(fetchSpy.mock.calls[0][0])).toContain('/projects/p1/repository/detect')
  })

  it('asks for a token with the provider guide for a private repository', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      jsonResponse({
        ...publicRepo,
        provider: 'GitLab',
        host: 'gitlab.com',
        isPublic: false,
        tokenRequired: true,
        defaultBranch: null,
      }),
    )
    renderPage()

    await userEvent.type(screen.getByLabelText('Lien du dépôt'), 'https://gitlab.com/acme/app')

    expect(await screen.findByLabelText('Jeton d’accès')).toBeInTheDocument()
    expect(screen.getByText('Privé ou introuvable')).toBeInTheDocument()
    expect(screen.getByText('read_api')).toBeInTheDocument()
    expect(screen.getByRole('listitem', { current: 'step' })).toHaveTextContent('Jeton')
  })

  it('shows why a link is refused', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      jsonResponse(
        {
          type: 'https://flowlens.dev/errors/unsupported-host',
          title: 'Hébergeur non reconnu.',
          status: 422,
        },
        422,
      ),
    )
    renderPage()

    await userEvent.type(screen.getByLabelText('Lien du dépôt'), 'https://code.example.ma/a/b')

    expect(await screen.findByText('Hébergeur non reconnu.')).toBeInTheDocument()
  })
})
