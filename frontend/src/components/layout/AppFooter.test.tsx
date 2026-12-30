import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import { AppFooter } from './AppFooter'

const auth = vi.hoisted(() => ({ status: 'anonymous' }))
vi.mock('@/features/auth/useAuth', () => ({ useAuth: () => auth }))

const renderFooter = (status: string) => {
  auth.status = status
  render(
    <MemoryRouter>
      <AppFooter />
    </MemoryRouter>,
  )
}

it('helps a visitor to sign up, and opens other sites in a new tab', () => {
  renderFooter('anonymous')

  expect(screen.getByRole('link', { name: 'Créer un compte' })).toHaveAttribute('href', '/register')
  expect(screen.getByRole('link', { name: 'Comment ça marche' })).toHaveAttribute(
    'href',
    '/#etapes',
  )
  expect(screen.queryByRole('link', { name: 'Mes projets' })).not.toBeInTheDocument()
  expect(screen.getByRole('link', { name: 'Accueil' })).not.toHaveAttribute('target')
  expect(screen.getByRole('link', { name: /GitHub/ })).toHaveAttribute('target', '_blank')
})

it('shows a signed-in user their own pages', () => {
  renderFooter('authenticated')

  expect(screen.getByRole('link', { name: 'Mes projets' })).toHaveAttribute('href', '/projects')
  expect(screen.queryByRole('link', { name: 'Se connecter' })).not.toBeInTheDocument()
})
