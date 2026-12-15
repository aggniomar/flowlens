import { screen, within } from '@testing-library/react'
import { ProjectsPage } from './ProjectsPage'
import { aProject, jsonResponse, renderWithProviders } from './testUtils'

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

  it('shows an error when the list cannot be loaded', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(jsonResponse({ title: 'Erreur' }, 500))

    renderWithProviders('/projects', <ProjectsPage />)

    expect(await screen.findByText(/Impossible de charger vos projets/)).toBeInTheDocument()
  })
})
