import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import type { Period } from './metricsApi'
import { PeriodPicker } from './PeriodPicker'

it('chooses a preset', async () => {
  const onChange = vi.fn<(period: Period) => void>()
  render(<PeriodPicker value={{ preset: '30', from: '', to: '' }} onChange={onChange} />)

  expect(screen.getByRole('radio', { name: '30 jours' })).toHaveAttribute('aria-checked', 'true')
  await userEvent.click(screen.getByRole('radio', { name: '90 jours' }))

  expect(onChange).toHaveBeenCalledWith({ preset: '90', from: '', to: '' })
  expect(screen.queryByLabelText('Du')).not.toBeInTheDocument()
})

it('shows two dates for a custom period', () => {
  render(
    <PeriodPicker
      value={{ preset: 'custom', from: '2026-12-01', to: '' }}
      onChange={vi.fn<(period: Period) => void>()}
    />,
  )

  expect(screen.getByLabelText('Du')).toHaveValue('2026-12-01')
  expect(screen.getByLabelText('Au')).toBeInTheDocument()
})
