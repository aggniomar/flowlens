import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route } from 'react-router'
import { NewProjectPage } from './NewProjectPage'
import { aProject, jsonResponse, renderWithProviders } from './testUtils'

function renderPage() {
  renderWithProviders(
    '/projects/new',
    <NewProjectPage />,
    <Route path="/projects/:id/repository" element={<h1>Lien du dépôt</h1>} />,
  )
}

describe('NewProjectPage', () => {
  afterEach(() => vi.restoreAllMocks())

  it('requires a name without calling the API', async () => {
    const fetchSpy = vi.spyOn(globalThis, 'fetch')
    renderPage()

    await userEvent.click(screen.getByRole('button', { name: 'Créer le projet' }))

    expect(await screen.findByText('Le nom du projet est obligatoire.')).toBeInTheDocument()
    expect(fetchSpy).not.toHaveBeenCalled()
  })

  it('creates the project and opens it', async () => {
    const project = aProject({ name: 'Mon projet' })
    const fetchSpy = vi.spyOn(globalThis, 'fetch').mockResolvedValue(jsonResponse(project, 201))
    renderPage()
    const user = userEvent.setup()

    await user.type(screen.getByLabelText('Nom du projet'), 'Mon projet')
    await user.type(screen.getByLabelText(/Description/), 'Notre API')
    await user.click(screen.getByRole('button', { name: 'Créer le projet' }))

    expect(await screen.findByRole('heading', { name: 'Lien du dépôt' })).toBeInTheDocument()
    const [, init] = fetchSpy.mock.calls[0]
    expect(JSON.parse(init?.body as string)).toEqual({
      name: 'Mon projet',
      description: 'Notre API',
    })
  })

  it('shows a taken name under the name field', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      jsonResponse(
        {
          type: 'https://flowlens.dev/errors/project-name-taken',
          title: 'Vous avez déjà un projet avec ce nom.',
          status: 409,
        },
        409,
      ),
    )
    renderPage()
    const user = userEvent.setup()

    await user.type(screen.getByLabelText('Nom du projet'), 'Doublon')
    await user.click(screen.getByRole('button', { name: 'Créer le projet' }))

    expect(await screen.findByText('Vous avez déjà un projet avec ce nom.')).toBeInTheDocument()
  })
})
