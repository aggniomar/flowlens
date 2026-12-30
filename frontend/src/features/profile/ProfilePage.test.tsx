import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useState } from 'react'
import { MemoryRouter, Route, Routes } from 'react-router'
import type { UserResponse } from '@/api/types'
import { AuthContext } from '@/features/auth/authContext'
import { aProject, jsonResponse } from '@/features/projects/testUtils'
import { ProfilePage } from './ProfilePage'

const salma: UserResponse = {
  id: 'u1',
  email: 'salma@atlas.example',
  firstName: 'Salma',
  lastName: 'Bennani',
  phone: '+212 600 000 000',
  jobTitle: 'Développeuse',
  company: {
    name: 'Atlas Digital',
    industry: 'Logiciel',
    size: '11-50',
    country: 'Maroc',
    city: 'Casablanca',
    address: '12 rue des Orangers',
    website: null,
    legalId: null,
  },
}

const logout = vi.fn<() => Promise<void>>(async () => {})

function App() {
  const [user, setUser] = useState(salma)
  return (
    <QueryClientProvider
      client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}
    >
      <AuthContext.Provider value={{ status: 'authenticated', user, logout, setUser }}>
        <MemoryRouter initialEntries={['/profile']}>
          <Routes>
            <Route path="/profile" element={<ProfilePage />} />
            <Route path="/" element={<p>Accueil</p>} />
          </Routes>
        </MemoryRouter>
      </AuthContext.Provider>
    </QueryClientProvider>
  )
}

/** Three projects, and `answer` for the calls to /me. Returns the calls to /me. */
function mockApi(answer: (init?: RequestInit) => Response = () => jsonResponse(salma)) {
  const calls: RequestInit[] = []
  vi.spyOn(globalThis, 'fetch').mockImplementation(async (input, init) => {
    if (String(input).endsWith('/projects')) {
      return jsonResponse([
        aProject({ provider: 'GitHub' }),
        aProject({ provider: 'GitLab' }),
        aProject(),
      ])
    }
    calls.push(init ?? {})
    return answer(init)
  })
  return calls
}

const card = () => within(screen.getByRole('complementary', { name: 'Aperçu de votre profil' }))

describe('ProfilePage', () => {
  afterEach(() => {
    vi.restoreAllMocks()
    logout.mockClear()
  })

  it('shows the identity card with the number of projects', async () => {
    mockApi()
    render(<App />)

    expect(card().getByText('Salma Bennani')).toBeInTheDocument()
    expect(card().getByText('SB')).toBeInTheDocument()
    expect(card().getByText('Casablanca, Maroc')).toBeInTheDocument()
    expect(card().getByText('salma@atlas.example')).toBeInTheDocument()
    expect(await card().findByRole('link', { name: '3 projets' })).toHaveAttribute(
      'href',
      '/projects',
    )
  })

  it('updates the card while typing, and "Annuler" brings the saved values back', async () => {
    const calls = mockApi()
    render(<App />)
    expect(screen.queryByRole('button', { name: 'Enregistrer' })).not.toBeInTheDocument()

    await userEvent.clear(screen.getByLabelText('Prénom'))
    await userEvent.type(screen.getByLabelText('Prénom'), 'Lina')

    expect(card().getByText('Lina Bennani')).toBeInTheDocument()
    expect(card().getByText('LB')).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Annuler' }))

    expect(card().getByText('Salma Bennani')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Enregistrer' })).not.toBeInTheDocument()
    expect(calls).toHaveLength(0)
  })

  it('saves the changes', async () => {
    const calls = mockApi((init) => jsonResponse({ ...salma, ...JSON.parse(String(init?.body)) }))
    render(<App />)

    await userEvent.type(screen.getByLabelText('Poste'), ' senior')
    await userEvent.click(screen.getByRole('button', { name: 'Enregistrer' }))

    expect(await screen.findByText('Profil enregistré.')).toBeInTheDocument()
    expect(calls[0].method).toBe('PUT')
    expect(JSON.parse(String(calls[0].body))).toMatchObject({
      jobTitle: 'Développeuse senior',
      company: { name: 'Atlas Digital', website: null },
    })
    expect(screen.queryByRole('button', { name: 'Enregistrer' })).not.toBeInTheDocument()
  })

  it('keeps the changes and says why when a field is wrong or the server fails', async () => {
    const calls = mockApi(() => jsonResponse({ title: 'Service indisponible.' }, 503))
    render(<App />)

    await userEvent.clear(screen.getByLabelText('Ville'))
    await userEvent.click(screen.getByRole('button', { name: 'Enregistrer' }))
    expect(await screen.findByText('La ville est obligatoire.')).toBeInTheDocument()
    expect(screen.getByText('Vérifiez les champs signalés en rouge.')).toBeInTheDocument()
    expect(calls).toHaveLength(0)

    await userEvent.type(screen.getByLabelText('Ville'), 'Rabat')
    await userEvent.click(screen.getByRole('button', { name: 'Enregistrer' }))
    expect(await screen.findByText('Service indisponible.')).toBeInTheDocument()
    expect(screen.getByLabelText('Ville')).toHaveValue('Rabat')
  })

  it('deletes the account only after the confirmation', async () => {
    const calls = mockApi(() => new Response(null, { status: 204 }))
    render(<App />)

    await userEvent.click(screen.getByRole('button', { name: 'Supprimer mon compte' }))
    const dialog = await screen.findByRole('alertdialog')
    expect(calls).toHaveLength(0)

    await userEvent.click(within(dialog).getByRole('button', { name: 'Supprimer définitivement' }))

    expect(await screen.findByText('Accueil')).toBeInTheDocument()
    expect(calls[0].method).toBe('DELETE')
    expect(logout).toHaveBeenCalledOnce()
  })
})
