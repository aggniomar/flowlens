import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { ProjectDashboard } from './ProjectDashboard'
import { doraMetrics, jsonResponse, renderWithProviders } from './testUtils'

/** The activity answers with an error: only the DORA part and the requests matter here. */
function mockApi(dora: () => Response = () => jsonResponse(doraMetrics())) {
  const urls: string[] = []
  vi.spyOn(globalThis, 'fetch').mockImplementation(async (input) => {
    const url = String(input)
    urls.push(url)
    if (url.includes('/metrics/dora')) return dora()
    if (url.includes('/metrics/timeseries')) return jsonResponse({ points: [] })
    return jsonResponse({ title: 'boom' }, 500)
  })
  return urls
}

function renderDashboard() {
  renderWithProviders(
    '/projects/p1',
    <ProjectDashboard projectId="p1" lastSyncAt="2026-12-15T10:00:00Z" />,
  )
}

afterEach(() => vi.restoreAllMocks())

it('shows the five DORA metrics', async () => {
  mockApi()
  renderDashboard()

  expect(await screen.findByRole('group', { name: 'Fréquence de déploiement' })).toHaveTextContent(
    '1,4 / semaine',
  )
  expect(screen.getByRole('group', { name: 'Délai de livraison' })).toHaveTextContent('6 h')
  expect(screen.getByRole('group', { name: 'Taux d’échec' })).toHaveTextContent('2 / 5')
  expect(screen.getByRole('group', { name: 'Temps de rétablissement' })).toHaveTextContent('N/A')
  expect(screen.getByRole('group', { name: 'Taux de reprise' })).toHaveTextContent('0 %')
})

it('asks again for DORA and the activity when the period changes', async () => {
  const urls = mockApi()
  renderDashboard()
  await screen.findByRole('group', { name: 'Délai de livraison' })
  expect(urls.some((u) => u.includes('/projects/p1/metrics/dora?from='))).toBe(true)

  await userEvent.click(screen.getByRole('radio', { name: 'Tout' }))

  // The whole history: no dates, only the time zone of the heatmap.
  await waitFor(() => {
    expect(urls).toContain('/api/v1/projects/p1/metrics/dora')
    expect(urls.some((u) => u.startsWith('/api/v1/projects/p1/metrics/activity?timeZone='))).toBe(
      true,
    )
  })
})

it('still shows the activity when DORA cannot be loaded', async () => {
  mockApi(() => jsonResponse({ title: 'boom' }, 500))
  renderDashboard()

  expect(
    await screen.findByText('Les métriques DORA n’ont pas pu être chargées.'),
  ).toBeInTheDocument()
  expect(screen.getByRole('heading', { name: 'Activité' })).toBeInTheDocument()
  expect(screen.getByRole('radiogroup', { name: 'Période' })).toBeInTheDocument()
})
