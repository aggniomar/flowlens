import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router'
import { RegisterPage } from './RegisterPage'

function renderPage() {
  render(
    <MemoryRouter initialEntries={['/register']}>
      <Routes>
        <Route path="/register" element={<RegisterPage />} />
        <Route path="/check-email" element={<h1>Vérifiez votre boîte mail</h1>} />
      </Routes>
    </MemoryRouter>,
  )
}

describe('RegisterPage', () => {
  afterEach(() => vi.restoreAllMocks())

  it('shows both mandatory sections', () => {
    renderPage()

    expect(screen.getByRole('group', { name: 'Vos informations' })).toBeInTheDocument()
    expect(screen.getByRole('group', { name: 'Votre entreprise' })).toBeInTheDocument()
  })

  it('shows validation errors without calling the API', async () => {
    const fetchSpy = vi.spyOn(globalThis, 'fetch')
    renderPage()

    await userEvent.click(screen.getByRole('button', { name: 'Créer mon compte' }))

    expect(await screen.findByText('Le prénom est obligatoire.')).toBeInTheDocument()
    expect(screen.getByText('La raison sociale est obligatoire.')).toBeInTheDocument()
    expect(fetchSpy).not.toHaveBeenCalled()
  })

  it('registers and goes to the check-email page', async () => {
    const fetchSpy = vi
      .spyOn(globalThis, 'fetch')
      .mockResolvedValue(new Response(JSON.stringify({ message: 'ok' }), { status: 202 }))
    renderPage()
    const user = userEvent.setup()

    await user.type(screen.getByLabelText('Prénom'), 'Omar')
    await user.type(screen.getByLabelText('Nom'), 'Aggni')
    await user.type(screen.getByLabelText('Téléphone'), '0612345678')
    await user.type(screen.getByLabelText('Poste'), 'Développeur')
    await user.type(screen.getByLabelText('E-mail'), 'omar@example.com')
    await user.type(screen.getByLabelText('Mot de passe'), 'Secret#2026')
    await user.type(screen.getByLabelText('Confirmer le mot de passe'), 'Secret#2026')
    await user.type(screen.getByLabelText('Raison sociale'), 'Acme')
    await user.type(screen.getByLabelText('Secteur'), 'Logiciel')
    await user.selectOptions(screen.getByLabelText('Taille (salariés)'), '11-50')
    await user.type(screen.getByLabelText('Ville'), 'Rabat')
    await user.type(screen.getByLabelText('Adresse'), '1 rue X')
    await user.click(screen.getByRole('button', { name: 'Créer mon compte' }))

    expect(
      await screen.findByRole('heading', { name: 'Vérifiez votre boîte mail' }),
    ).toBeInTheDocument()
    const [url, init] = fetchSpy.mock.calls[0]
    expect(url).toBe('/api/v1/auth/register')
    expect(JSON.parse(init!.body as string)).toMatchObject({
      email: 'omar@example.com',
      company: { name: 'Acme', size: '11-50', website: null },
    })
  })
})
