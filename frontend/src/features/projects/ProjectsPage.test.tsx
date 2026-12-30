import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { ProjectsPage } from './ProjectsPage'
import { aProject, doraMetrics, jsonResponse, renderWithProviders } from './testUtils'

/** The list of projects, and one DORA answer for every analysed project. */
function mockApi(projects: ReturnType<typeof aProject>[], dora: () => Response) {
  const urls: string[] = []
  vi.spyOn(globalThis, 'fetch').mockImplementation(async (input) => {
    const url = String(input)
    urls.push(url)
    return url.includes('/metrics/dora') ? dora() : jsonResponse(projects)
  })
  return urls
}

const analysed = aProject({
  id: 'p1',
  name: 'API paiements',
  status: 'Ready',
  provider: 'GitHub',
  isPrivate: false,
  lastSyncAt: '2026-12-15T10:00:00Z',
})

describe('ProjectsPage', () => {
  afterEach(() => vi.restoreAllMocks())

  it('shows the empty state when the user has no project', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(jsonResponse([]))

    renderWithProviders('/projects', <ProjectsPage />)

    expect(await screen.findByText('Aucun projet, créez-en un')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Nouveau projet' })).toHaveAttribute(
      'href',
      '/projects/new',
    )
  })

  it('shows one card per project with its state', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      jsonResponse([
        aProject({ name: 'API paiements', status: 'Ready', provider: 'GitHub', isPrivate: true }),
        aProject({ name: 'Site vitrine' }),
      ]),
    )

    renderWithProviders('/projects', <ProjectsPage />)

    const list = await screen.findByRole('list', { name: 'Projets' })
    const cards = within(list).getAllByRole('listitem')
    expect(cards).toHaveLength(2)
    expect(within(cards[0]).getByText('API paiements')).toBeInTheDocument()
    expect(within(cards[0]).getByText('Prêt')).toBeInTheDocument()
    expect(within(cards[0]).getByText('GitHub')).toBeInTheDocument()
    expect(within(cards[0]).getByText('Privé')).toBeInTheDocument()
    expect(within(cards[1]).getByText('Vide')).toBeInTheDocument()
  })

  it('shows the deployment frequency and the lead time of the last 30 days', async () => {
    const urls = mockApi([analysed], () => jsonResponse(doraMetrics()))

    renderWithProviders('/projects', <ProjectsPage />)

    const card = await screen.findByRole('listitem')
    expect(await within(card).findByText('1,4 / semaine')).toBeInTheDocument()
    expect(within(card).getByText('6 h')).toBeInTheDocument()
    expect(within(card).getByText('Déploiements (30 j)')).toBeInTheDocument()
    expect(within(card).getByText('Délai de livraison (30 j)')).toBeInTheDocument()
    expect(urls.some((u) => u.includes('/projects/p1/metrics/dora?from='))).toBe(true)
  })

  it('shows N/A for a metric that cannot be computed', async () => {
    const answer = doraMetrics()
    answer.metrics = answer.metrics.map((m) => ({
      ...m,
      value: null,
      basis: 'UNAVAILABLE',
      level: null,
    }))
    mockApi([analysed], () => jsonResponse(answer))

    renderWithProviders('/projects', <ProjectsPage />)

    expect(await screen.findAllByText('N/A')).toHaveLength(2)
  })

  it('asks nothing for a project that was never analysed', async () => {
    const urls = mockApi([aProject({ name: 'Vide' })], () => jsonResponse(doraMetrics()))

    renderWithProviders('/projects', <ProjectsPage />)

    await screen.findByRole('listitem')
    expect(urls.filter((u) => u.includes('/metrics/'))).toEqual([])
    expect(screen.queryByText('Déploiements (30 j)')).not.toBeInTheDocument()
  })

  it('keeps the card usable when DORA cannot be loaded', async () => {
    const urls = mockApi([analysed], () => jsonResponse({ title: 'boom' }, 500))

    renderWithProviders('/projects', <ProjectsPage />)

    const card = await screen.findByRole('listitem')
    await waitFor(() => expect(urls.some((u) => u.includes('/metrics/dora'))).toBe(true))
    expect(await within(card).findAllByText('—')).toHaveLength(2)
    expect(within(card).getByRole('link')).toHaveAttribute('href', '/projects/p1')
  })

  it('shows a taken name in the edit window of a card', async () => {
    vi.spyOn(globalThis, 'fetch').mockImplementation(async (_, init) =>
      init?.method === 'PATCH'
        ? jsonResponse(
            {
              type: 'https://flowlens.dev/errors/project-name-taken',
              title: 'Vous avez déjà un projet avec ce nom.',
              status: 409,
            },
            409,
          )
        : jsonResponse([aProject({ name: 'Vide' })]),
    )
    renderWithProviders('/projects', <ProjectsPage />)
    const user = userEvent.setup()

    await user.click(await screen.findByRole('button', { name: 'Modifier « Vide »' }))
    await user.type(screen.getByLabelText('Nom du projet'), ' 2')
    await user.click(screen.getByRole('button', { name: 'Enregistrer' }))

    expect(await screen.findByText('Vous avez déjà un projet avec ce nom.')).toBeInTheDocument()
    expect(screen.getByRole('dialog', { name: 'Modifier le projet' })).toBeInTheDocument()
  })

  it('deletes a project from its card and stays on the list', async () => {
    let projects = [aProject({ id: 'p1', name: 'Essai' }), aProject({ id: 'p2', name: 'Gardé' })]
    const deleted: string[] = []
    vi.spyOn(globalThis, 'fetch').mockImplementation(async (input, init) => {
      if (init?.method === 'DELETE') {
        deleted.push(String(input))
        projects = projects.slice(1)
        return new Response(null, { status: 204 })
      }
      return jsonResponse(projects)
    })
    renderWithProviders('/projects', <ProjectsPage />)
    const user = userEvent.setup()

    await user.click(await screen.findByRole('button', { name: 'Supprimer « Essai »' }))
    expect(deleted).toEqual([])
    await user.click(screen.getByRole('button', { name: 'Supprimer définitivement' }))

    await waitFor(() => expect(screen.queryByText('Essai')).not.toBeInTheDocument())
    expect(screen.getByText('Gardé')).toBeInTheDocument()
    expect(deleted).toEqual(['/api/v1/projects/p1'])
  })

  it('shows an error when the list cannot be loaded', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(jsonResponse({ title: 'Erreur' }, 500))

    renderWithProviders('/projects', <ProjectsPage />)

    expect(await screen.findByText(/Impossible de charger vos projets/)).toBeInTheDocument()
  })
})
