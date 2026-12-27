import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import { HomePage } from './HomePage'

vi.mock('@/features/auth/useAuth', () => ({ useAuth: () => ({ status: 'anonymous' }) }))

it('presents GitHub and GitLab as available and Bitbucket as coming soon', () => {
  render(
    <MemoryRouter>
      <HomePage />
    </MemoryRouter>,
  )

  const [github, gitlab, bitbucket] = screen.getAllByRole('listitem')
  expect(github).toHaveTextContent(/^GitHub$/)
  expect(gitlab).toHaveTextContent(/^GitLab$/)
  expect(bitbucket).toHaveTextContent('BitbucketBientôt disponible')
})
