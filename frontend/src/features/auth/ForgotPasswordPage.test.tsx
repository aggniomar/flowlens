import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { expect, it, vi } from 'vitest'
import { authApi } from './authApi'
import { ForgotPasswordPage } from './ForgotPasswordPage'

it('reminds the user of the spam folder once the link is requested', async () => {
  vi.spyOn(authApi, 'forgotPassword').mockResolvedValue({ message: 'Lien envoyé.' })
  render(
    <MemoryRouter>
      <ForgotPasswordPage />
    </MemoryRouter>,
  )
  expect(screen.queryByText(/courriers indésirables/)).not.toBeInTheDocument()

  await userEvent.type(screen.getByLabelText('E-mail'), 'omar@example.com')
  await userEvent.click(screen.getByRole('button', { name: 'Envoyer le lien' }))

  expect(await screen.findByText('Lien envoyé.')).toBeInTheDocument()
  expect(screen.getByText(/courriers indésirables \(spam\)/)).toBeInTheDocument()
})
