import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route } from 'react-router'
import type { SyncJobResponse } from '@/api/types'
import { ProjectPage } from './ProjectPage'
import { aProject, doraMetrics, jsonResponse, renderWithProviders } from './testUtils'

function aJob(overrides: Partial<SyncJobResponse> = {}): SyncJobResponse {
  return {
    id: 'job-1',
    projectId: 'p1',
    trigger: 'Initial',
    status: 'Running',
    createdAt: '2026-12-15T10:00:00Z',
    startedAt: '2026-12-15T10:00:01Z',
    finishedAt: null,
    resumeAt: null,
    error: null,
    resources: [
      { name: 'commits', status: 'Succeeded', count: 120 },
      { name: 'pullRequests', status: 'Running', count: 14 },
      { name: 'pipelines', status: 'Pending', count: 0 },
    ],
    ...overrides,
  }
}

/** Answers the project, its jobs (one answer per call, the last one repeats) and the "Resynchroniser" call. */
function mockApi(
  jobAnswers: SyncJobResponse[][],
  project = aProject({
    id: 'p1',
    name: 'Boutique',
    provider: 'GitHub',
    isPrivate: false,
    status: 'Analyzing',
  }),
) {
  let call = 0
  const starts: string[] = []
  vi.spyOn(globalThis, 'fetch').mockImplementation(async (input, init) => {
    const url = String(input)
    if (url.endsWith('/sync-jobs')) {
      return jsonResponse(jobAnswers[Math.min(call++, jobAnswers.length - 1)])
    }
    if (init?.method === 'DELETE') {
      starts.push(`DELETE ${url}`)
      return new Response(null, { status: 204 })
    }
    if (url.endsWith('/sync') && init?.method === 'POST') {
      starts.push(url)
      return jsonResponse(aJob({ id: 'job-2', trigger: 'Manual', status: 'Pending' }), 202)
    }
    return jsonResponse(project)
  })
  return starts
}

function renderPage() {
  renderWithProviders(
    '/projects/p1',
    <ProjectPage />,
    <Route path="/projects" element={<h1>Mes projets</h1>} />,
    '/projects/:id',
  )
}

describe('ProjectPage', () => {
  afterEach(() => vi.restoreAllMocks())

  it('shows the progress of the running analysis per resource', async () => {
    mockApi([[aJob()]])
    renderPage()

    expect(await screen.findByRole('heading', { name: 'Analyse en cours' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Boutique' })).toBeInTheDocument()
    expect(within(screen.getByLabelText('Commits')).getByText('120')).toBeInTheDocument()
    expect(
      within(screen.getByLabelText('Pull requests et revues')).getByText('14'),
    ).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Resynchroniser' })).toBeDisabled()
  })

  it('polls until the analysis is finished', async () => {
    mockApi([[aJob()], [aJob({ status: 'Succeeded', finishedAt: '2026-12-15T10:02:00Z' })]])
    renderPage()

    expect(await screen.findByRole('heading', { name: 'Analyse en cours' })).toBeInTheDocument()
    expect(
      await screen.findByRole('heading', { name: 'Analyse terminée' }, { timeout: 4000 }),
    ).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Resynchroniser' })).toBeEnabled()
  })

  it('reloads the metrics when an analysis ends', async () => {
    const finished = aJob({ status: 'Succeeded', finishedAt: '2026-12-15T10:02:00Z' })
    let jobCalls = 0
    let metricCalls = 0
    vi.spyOn(globalThis, 'fetch').mockImplementation(async (input) => {
      const url = String(input)
      if (url.endsWith('/sync-jobs')) return jsonResponse([jobCalls++ === 0 ? aJob() : finished])
      if (url.includes('/metrics/dora')) {
        metricCalls++
        return jsonResponse(doraMetrics())
      }
      if (url.includes('/metrics/')) return jsonResponse({ title: 'not tested here' }, 500)
      // Slower than the jobs: the page learns that the analysis is over before it asks for the project again.
      await new Promise((resolve) => setTimeout(resolve, 200))
      return jsonResponse(
        aProject({
          id: 'p1',
          provider: 'GitHub',
          lastSyncAt: jobCalls > 1 ? '2026-12-15T10:02:00Z' : '2026-12-14T10:00:00Z',
        }),
      )
    })
    renderPage()

    await screen.findByRole('group', { name: 'Délai de livraison' })
    expect(metricCalls).toBe(1)
    await waitFor(() => expect(metricCalls).toBe(2), { timeout: 6000 })
  }, 10_000)

  it('starts a new analysis with "Resynchroniser"', async () => {
    const starts = mockApi([[aJob({ status: 'Succeeded' })]])
    renderPage()

    await userEvent.click(await screen.findByRole('button', { name: 'Resynchroniser' }))

    await waitFor(() => expect(starts).toEqual(['/api/v1/projects/p1/sync']))
  })

  it('explains a quota pause and still lets the user resume at once', async () => {
    mockApi([[aJob({ status: 'Partial', resumeAt: '2026-12-15T11:00:00Z' })]])
    renderPage()

    expect(await screen.findByText(/Quota de l’API atteint/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Resynchroniser' })).toBeEnabled()
  })

  it('changes the name and clears the description', async () => {
    const saved: unknown[] = []
    let project = aProject({ id: 'p1', name: 'Essai', description: 'Ancienne' })
    vi.spyOn(globalThis, 'fetch').mockImplementation(async (input, init) => {
      if (String(input).endsWith('/sync-jobs')) return jsonResponse([])
      if (init?.method === 'PATCH') {
        saved.push(JSON.parse(init.body as string))
        project = { ...project, name: 'Boutique', description: null }
      }
      return jsonResponse(project)
    })
    renderPage()
    const user = userEvent.setup()

    await user.click(await screen.findByRole('button', { name: 'Modifier « Essai »' }))
    const name = screen.getByLabelText('Nom du projet')
    expect(name).toHaveValue('Essai')
    await user.clear(name)
    await user.type(name, 'Boutique')
    await user.clear(screen.getByLabelText(/Description/))
    await user.click(screen.getByRole('button', { name: 'Enregistrer' }))

    expect(await screen.findByRole('heading', { name: 'Boutique' })).toBeInTheDocument()
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    expect(saved).toEqual([{ name: 'Boutique', description: '' }])
  })

  it('deletes the project after a confirmation and goes back to the list', async () => {
    const calls = mockApi([[]], aProject({ id: 'p1', name: 'Essai' }))
    renderPage()
    const user = userEvent.setup()

    await user.click(await screen.findByRole('button', { name: 'Supprimer « Essai »' }))
    expect(screen.getByRole('alertdialog', { name: 'Supprimer « Essai » ?' })).toBeInTheDocument()
    await waitFor(() => expect(screen.getByRole('button', { name: 'Annuler' })).toHaveFocus())
    expect(calls).toEqual([])
    await user.click(screen.getByRole('button', { name: 'Supprimer définitivement' }))

    expect(await screen.findByRole('heading', { name: 'Mes projets' })).toBeInTheDocument()
    expect(calls).toEqual(['DELETE /api/v1/projects/p1'])
  })

  it('keeps the project when the deletion is cancelled', async () => {
    const calls = mockApi([[]], aProject({ id: 'p1', name: 'Essai' }))
    renderPage()
    const user = userEvent.setup()

    await user.click(await screen.findByRole('button', { name: 'Supprimer « Essai »' }))
    await user.click(screen.getByRole('button', { name: 'Annuler' }))

    await waitFor(() => expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument())
    expect(calls).toEqual([])
  })

  it('offers to add a repository when the project has none', async () => {
    mockApi([[]], aProject({ id: 'p1', name: 'Vide' }))
    renderPage()

    expect(await screen.findByRole('link', { name: 'Ajouter un dépôt' })).toHaveAttribute(
      'href',
      '/projects/p1/repository',
    )
  })
})
