import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render } from '@testing-library/react'
import type { ReactElement } from 'react'
import { MemoryRouter, Route, Routes } from 'react-router'
import type { ProjectResponse } from '@/api/types'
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
