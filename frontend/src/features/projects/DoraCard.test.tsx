import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import type { DoraMetric } from '@/api/types'
import { DoraCard } from './DoraCard'
import { formatMetric } from './metricsApi'
import { aDoraMetric } from './testUtils'

function renderCard(overrides: Partial<DoraMetric> = {}) {
  render(<DoraCard metric={aDoraMetric(overrides)} />)
  return screen.getByRole('group')
}

it('shows the value, its level, its badge and how much data it uses', () => {
  const card = renderCard()

  expect(card).toHaveAccessibleName('Délai de livraison')
  expect(card).toHaveTextContent('6 h')
  expect(card).toHaveTextContent('Elite')
  expect(card).toHaveTextContent('DIRECT')
  expect(card).toHaveTextContent('12 événements')
})

it('says how much data is missing', () => {
  const card = renderCard({ value: null, basis: 'INSUFFICIENT_DATA', level: null, events: 2 })

  expect(card).toHaveTextContent('Données insuffisantes')
  expect(card).toHaveTextContent('2 / 3 événements')
})

it('gives the reason of a metric that cannot be computed', () => {
  const card = renderCard({
    value: null,
    basis: 'UNAVAILABLE',
    level: null,
    events: 0,
    reason: 'Aucune PR fusionnée sur la période',
  })

  expect(card).toHaveTextContent('N/A')
  expect(card).toHaveTextContent('Aucune PR fusionnée sur la période')
  expect(card).not.toHaveTextContent('0')
})

it('opens the formula with the keyboard', async () => {
  renderCard()
  const user = userEvent.setup()

  await user.tab()
  expect(
    screen.getByRole('button', { name: 'Comment est calculé : Délai de livraison' }),
  ).toHaveFocus()
  await user.keyboard('{Enter}')

  expect(await screen.findByRole('dialog')).toHaveTextContent(/médiane/i)
})

describe('formatMetric', () => {
  it.each<[Partial<DoraMetric>, string]>([
    [{ unit: 'per_week', value: 1.4 }, '1,4 / semaine'],
    [{ unit: 'per_week', value: 0.5 }, '2,1 / mois'],
    [{ unit: 'per_week', value: 0.01 }, '< 0,1 / mois'],
    [{ unit: 'hours', value: 72 }, '3 j'],
    [{ unit: 'percent', value: 0 }, '0 %'],
    [{ value: null, basis: 'INSUFFICIENT_DATA' }, 'Données insuffisantes'],
    [{ value: null, basis: 'UNAVAILABLE' }, 'N/A'],
  ])('formats %o', (metric, expected) => {
    expect(formatMetric(aDoraMetric(metric))).toBe(expected)
  })
})
