import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route } from 'react-router'
import type { CredentialResponse, RepositoryDetection } from '@/api/types'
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

const privateRepo: RepositoryDetection = {
  ...publicRepo,
  provider: 'GitLab',
  host: 'gitlab.com',
  isPublic: false,
  tokenRequired: true,
  defaultBranch: null,
}

const savedToken: CredentialResponse = {
  id: 'cred-1',
  provider: 'GitLab',
  host: 'gitlab.com',
  externalLogin: 'omar',
  status: 'Active',
  createdAt: '2026-12-15T10:00:00Z',
  updatedAt: '2026-12-15T10:00:00Z',
}

/** Answers each API route; records the add-repository requests. */
function mockApi(
  detection: unknown,
  {
    credentials = [] as CredentialResponse[],
    add = jsonResponse({}, 202),
    detectStatus = 200,
  } = {},
) {
  const addBodies: unknown[] = []
  vi.spyOn(globalThis, 'fetch').mockImplementation(async (input, init) => {
    const url = String(input)
    if (url.endsWith('/repository/detect')) {
      return jsonResponse(detection, detectStatus)
    }
    if (url.endsWith('/credentials')) {
      return jsonResponse(credentials)
    }
    if (url.endsWith('/repository')) {
      addBodies.push(JSON.parse(init?.body as string))
      return add.clone()
    }
    return jsonResponse([])
  })
  return addBodies
}

function renderPage() {
  renderWithProviders(
    '/projects/p1/repository',
    <RepositoryStepPage />,
    <Route path="/projects/:id" element={<h1>Page du projet</h1>} />,
    '/projects/:id/repository',
  )
}

describe('RepositoryStepPage', () => {
  afterEach(() => vi.restoreAllMocks())

  it('adds a public repository without a token and opens the project page', async () => {
    const addBodies = mockApi(publicRepo)
    renderPage()
    const user = userEvent.setup()

    await user.type(screen.getByLabelText('Lien du dépôt'), 'git@github.com:acme/app.git')
    expect(
      await screen.findByText('Dépôt public : aucun jeton n’est nécessaire.'),
    ).toBeInTheDocument()
    expect(screen.getByText('acme/app')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Ajouter le dépôt et lancer l’analyse' }))

    expect(await screen.findByRole('heading', { name: 'Page du projet' })).toBeInTheDocument()
    expect(addBodies).toEqual([
      { url: 'git@github.com:acme/app.git', token: null, credentialId: null },
    ])
  })

  it('asks for a token with the provider guide for a private repository', async () => {
    const addBodies = mockApi(privateRepo)
    renderPage()
    const user = userEvent.setup()

    await user.type(screen.getByLabelText('Lien du dépôt'), 'https://gitlab.com/acme/app')
    const button = await screen.findByRole('button', {
      name: 'Ajouter le dépôt et lancer l’analyse',
    })

    expect(screen.getByText('Privé ou introuvable')).toBeInTheDocument()
    expect(screen.getByText('read_api')).toBeInTheDocument()
    expect(screen.getByRole('listitem', { current: 'step' })).toHaveTextContent('Jeton')
    expect(button).toBeDisabled()

    await user.type(screen.getByLabelText('Jeton d’accès'), 'glpat-123')
    await user.click(button)

    expect(await screen.findByRole('heading', { name: 'Page du projet' })).toBeInTheDocument()
    expect(addBodies[0]).toEqual({
      url: 'https://gitlab.com/acme/app',
      token: 'glpat-123',
      credentialId: null,
    })
  })

  it('offers the token already saved for the same host', async () => {
    const addBodies = mockApi(privateRepo, { credentials: [savedToken] })
    renderPage()
    const user = userEvent.setup()

    await user.type(screen.getByLabelText('Lien du dépôt'), 'https://gitlab.com/acme/app')
    await user.click(await screen.findByLabelText('Jeton enregistré pour gitlab.com (omar)'))
    await user.click(screen.getByRole('button', { name: 'Ajouter le dépôt et lancer l’analyse' }))

    expect(await screen.findByRole('heading', { name: 'Page du projet' })).toBeInTheDocument()
    expect(addBodies[0]).toEqual({
      url: 'https://gitlab.com/acme/app',
      token: null,
      credentialId: 'cred-1',
    })
  })

  it('shows a refused token under the token field', async () => {
    mockApi(privateRepo, {
      add: jsonResponse(
        {
          type: 'https://flowlens.dev/errors/invalid-token',
          title: 'Le fournisseur refuse ce jeton.',
          status: 422,
        },
        422,
      ),
    })
    renderPage()
    const user = userEvent.setup()

    await user.type(screen.getByLabelText('Lien du dépôt'), 'https://gitlab.com/acme/app')
    await user.type(await screen.findByLabelText('Jeton d’accès'), 'revoked')
    await user.click(screen.getByRole('button', { name: 'Ajouter le dépôt et lancer l’analyse' }))

    expect(await screen.findByText('Le fournisseur refuse ce jeton.')).toBeInTheDocument()
  })

  it('shows why a link is refused', async () => {
    mockApi(
      {
        type: 'https://flowlens.dev/errors/unsupported-host',
        title: 'Hébergeur non reconnu.',
        status: 422,
      },
      { detectStatus: 422 },
    )
    renderPage()

    await userEvent.type(screen.getByLabelText('Lien du dépôt'), 'https://code.example.ma/a/b')

    expect(await screen.findByText('Hébergeur non reconnu.')).toBeInTheDocument()
  })

  it.each([true, false])(
    'says at once that Bitbucket is coming soon, without asking for a token (public: %s)',
    async (isPublic) => {
      mockApi({
        provider: 'Bitbucket',
        isSelfHosted: false,
        host: 'bitbucket.org',
        path: 'acme/app',
        webUrl: 'https://bitbucket.org/acme/app',
        isPublic,
        tokenRequired: !isPublic,
        defaultBranch: null,
      })
      renderPage()

      await userEvent.type(screen.getByLabelText('Lien du dépôt'), 'https://bitbucket.org/acme/app')

      expect(await screen.findByText(/Bitbucket sera bientôt disponible/)).toBeInTheDocument()
      expect(screen.queryByLabelText('Jeton d’accès')).not.toBeInTheDocument()
      expect(screen.queryByRole('button', { name: /Ajouter le dépôt/ })).not.toBeInTheDocument()
    },
  )
})
