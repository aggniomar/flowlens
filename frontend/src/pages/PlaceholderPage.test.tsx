import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router'
import { PlaceholderPage } from './PlaceholderPage'

describe('PlaceholderPage', () => {
  it('renders the given title', () => {
    render(
      <MemoryRouter>
        <PlaceholderPage title="Mes projets" />
      </MemoryRouter>,
    )

    expect(screen.getByRole('heading', { name: 'Mes projets' })).toBeInTheDocument()
  })
})
