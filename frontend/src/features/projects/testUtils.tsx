import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render } from '@testing-library/react'
import type { ReactElement } from 'react'
import { MemoryRouter, Route, Routes } from 'react-router'
import type { DoraMetric, DoraMetricsResponse, ProjectResponse } from '@/api/types'
import { AuthContext, type AuthContextValue } from '@/features/auth/authContext'

const auth: AuthContextValue = {
  status: 'authenticated',
  user: null,
  logout: async () => {},
  setUser: () => {},
}

/** Renders a page at `path` with a fresh query client, an authenticated context and a target route. */
export function renderWithProviders(
  path: string,
  page: ReactElement,
  extraRoutes?: ReactElement,
  routePath = path,
) {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  return render(
    <QueryClientProvider client={client}>
      <AuthContext.Provider value={auth}>
        <MemoryRouter initialEntries={[path]}>
          <Routes>
            <Route path={routePath} element={page} />
            {extraRoutes}
          </Routes>
        </MemoryRouter>
      </AuthContext.Provider>
    </QueryClientProvider>,
  )
}

export function jsonResponse(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

export function aDoraMetric(overrides: Partial<DoraMetric> = {}): DoraMetric {
  return {
    key: 'changeLeadTime',
    value: 6,
    unit: 'hours',
    basis: 'DIRECT',
    level: 'ELITE',
    events: 12,
    required: 3,
    reason: null,
    ...overrides,
  }
}

/** One of each case: direct, insufficient, unavailable and proxy. */
export function doraMetrics(overrides: Partial<DoraMetricsResponse> = {}): DoraMetricsResponse {
  return {
    projectId: 'p1',
    from: null,
    to: '2026-12-15T12:00:00Z',
    deploymentSource: 'DEPLOYMENTS',
    metrics: [
      aDoraMetric({
        key: 'deploymentFrequency',
        value: 1.4,
        unit: 'per_week',
        level: 'HIGH',
        events: 2,
        required: 1,
      }),
      aDoraMetric(),
      aDoraMetric({
        key: 'changeFailureRate',
        value: null,
        unit: 'percent',
        basis: 'INSUFFICIENT_DATA',
        level: null,
        events: 2,
        required: 5,
      }),
      aDoraMetric({
        key: 'failedDeploymentRecoveryTime',
        value: null,
        basis: 'UNAVAILABLE',
        level: null,
        events: 0,
        reason: 'Aucun échec sur la période',
      }),
      aDoraMetric({
        key: 'deploymentReworkRate',
        value: 0,
        unit: 'percent',
        basis: 'PROXY',
        level: null,
        events: 9,
        required: 5,
      }),
    ],
    ...overrides,
  }
}

export function aProject(overrides: Partial<ProjectResponse> = {}): ProjectResponse {
  return {
    id: crypto.randomUUID(),
    name: 'Projet',
    description: null,
    status: 'Empty',
    provider: null,
    isPrivate: null,
    lastSyncAt: null,
    createdAt: '2026-12-15T10:00:00Z',
    updatedAt: '2026-12-15T10:00:00Z',
    ...overrides,
  }
}
