import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import type { ActivityMetricsResponse } from '@/api/types'
import { ProjectActivity } from './ProjectActivity'
import { jsonResponse, renderWithProviders } from './testUtils'

const kpis: ActivityMetricsResponse = {
  projectId: 'p1',
  from: null,
  to: '2026-12-15T12:00:00Z',
  commits: { total: 120, averageSize: 14.5, additions: 900, deletions: 300, heatmap: [] },
  contributors: {
    active: 2,
    distribution: [
      { author: 'omar', commits: 80, share: 66.7 },
      { author: 'yassir', commits: 40, share: 33.3 },
    ],
    topShare: 66.7,
    busFactor: 1,
    activeDays: 20,
  },
  pullRequests: {
    opened: 10,
    outcomes: { merged: 7, closed: 1, open: 2 },
    merged: 8,
    closedWithoutMerge: 1,
    openNow: 2,
    cycleTimeHours: 6,
    timeToFirstReviewHours: null,
    reviewToMergeHours: 2,
    medianSize: 120,
    sizes: { s: 3, m: 4, l: 1, xl: 0 },
    mergedWithoutReviewRate: 25,
  },
  branches: { total: 5, inactive: 2 },
  ci: { runs: 30, successRate: 90, medianDurationMinutes: 4.5 },
  issues: { opened: 4, closed: 3, resolutionHours: 72, openBugs: 1 },
  releases: { count: 0, medianIntervalDays: null },
}

function mockApi() {
  const urls: string[] = []
  vi.spyOn(globalThis, 'fetch').mockImplementation(async (input) => {
    const url = String(input)
    urls.push(url)
    return url.includes('/metrics/timeseries') ? jsonResponse({ points: [] }) : jsonResponse(kpis)
  })
  return urls
}

function renderActivity() {
  renderWithProviders('/projects/p1', <ProjectActivity projectId="p1" />)
}

it('shows the KPIs of the last 30 days', async () => {
  const urls = mockApi()
  renderActivity()

  expect(await screen.findByRole('group', { name: 'Commits' })).toHaveTextContent('120')
  const pullRequests = screen.getByRole('group', { name: 'Pull requests' })
  expect(pullRequests).toHaveTextContent('10')
  expect(pullRequests).toHaveTextContent('7 fusionnées · 1 fermées · 2 en cours')
  expect(screen.getByRole('group', { name: 'Temps de cycle' })).toHaveTextContent('6 h')
  expect(screen.getByRole('group', { name: 'Avant la 1re revue' })).toHaveTextContent('—')
  expect(screen.getByRole('group', { name: 'Délai de résolution' })).toHaveTextContent('3 j')
  expect(screen.getByRole('group', { name: 'Part du plus actif' })).toHaveTextContent('66,7 %')
  expect(within(screen.getByRole('table')).getByText('yassir')).toBeInTheDocument()
  expect(urls.some((u) => u.includes('/projects/p1/metrics/activity?from='))).toBe(true)
})

it('asks again for the chosen period', async () => {
  const urls = mockApi()
  renderActivity()
  await screen.findByRole('group', { name: 'Commits' })

  await userEvent.click(screen.getByRole('radio', { name: 'Tout' }))

  // The whole history: no dates, only the time zone of the heatmap.
  await waitFor(() =>
    expect(urls.some((u) => u.startsWith('/api/v1/projects/p1/metrics/activity?timeZone='))).toBe(
      true,
    ),
  )
})

it('says when the KPIs cannot be loaded', async () => {
  vi.spyOn(globalThis, 'fetch').mockResolvedValue(jsonResponse({ title: 'boom' }, 500))
  renderActivity()

  expect(await screen.findByText('Les indicateurs n’ont pas pu être chargés.')).toBeInTheDocument()
})
