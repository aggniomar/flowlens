import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router'
import { expect, it } from 'vitest'
import { CheckEmailPage } from './CheckEmailPage'

it('tells the user to look in the spam folder', () => {
  render(
    <MemoryRouter initialEntries={[{ pathname: '/check-email', state: { email: 'a@b.ma' } }]}>
      <CheckEmailPage />
    </MemoryRouter>,
  )

  expect(screen.getByText('a@b.ma')).toBeInTheDocument()
  expect(screen.getByRole('status')).toHaveTextContent(/courriers indésirables \(spam\)/)
})
