import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { beforeEach, expect, it, vi } from 'vitest'
import { HomePage } from './HomePage'

const auth = vi.hoisted(() => ({ status: 'anonymous' }))
vi.mock('@/features/auth/useAuth', () => ({ useAuth: () => auth }))

beforeEach(() => {
  auth.status = 'anonymous'
})

const renderPage = () =>
  render(
    <MemoryRouter>
      <HomePage />
    </MemoryRouter>,
  )

it('presents GitHub and GitLab as available and Bitbucket as coming soon', () => {
  renderPage()

  const list = screen.getByRole('list', { name: 'Plateformes prises en charge' })
  const [github, gitlab, bitbucket] = within(list).getAllByRole('listitem')
  expect(github).toHaveTextContent(/^GitHub$/)
  expect(gitlab).toHaveTextContent(/^GitLab$/)
  expect(bitbucket).toHaveTextContent('Bitbucket (bientôt disponible)')
})

it('marks the dashboard preview as an example', () => {
  renderPage()

  expect(screen.getByRole('img', { name: /^Exemple/ })).toBeInTheDocument()
})

it('opens each DORA metric to explain how it is calculated', async () => {
  renderPage()

  for (const [name, calculation] of [
    ['Fréquence de déploiement', /Déploiements réussis en production ÷/],
    ['Délai de livraison', /Médiane du temps entre l’écriture d’un commit/],
    ['Taux d’échec', /Déploiements en échec ÷/],
    ['Temps de rétablissement', /entre un déploiement en échec et le suivant réussi/],
    ['Taux de reprise', /Pull requests « revert »/],
  ] as const) {
    const metric = screen.getByRole('button', { name: new RegExp(name) })
    expect(metric).toHaveAttribute('aria-expanded', 'false')
    expect(screen.queryByText(calculation)).not.toBeInTheDocument()

    await userEvent.click(metric)
    expect(metric).toHaveAttribute('aria-expanded', 'true')
    expect(screen.getByText(calculation)).toBeVisible()
  }
})

it('offers to sign up or sign in to a visitor, with a visible border on the second button', () => {
  renderPage()

  expect(screen.getAllByRole('link', { name: 'Créer un compte' })[0]).toHaveAttribute(
    'href',
    '/register',
  )
  const signIn = screen.getAllByRole('link', { name: 'Se connecter' })[0]
  expect(signIn).toHaveAttribute('href', '/login')
  expect(signIn).toHaveClass('border-border')
  expect(signIn).not.toHaveClass('border-transparent')
})

it('sends a signed-in user to their projects', () => {
  auth.status = 'authenticated'
  renderPage()

  expect(screen.getAllByRole('link', { name: 'Voir mes projets' })[0]).toHaveAttribute(
    'href',
    '/projects',
  )
  expect(screen.queryByRole('link', { name: 'Se connecter' })).not.toBeInTheDocument()
})
