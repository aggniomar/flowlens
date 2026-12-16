import { formatHours, formatPercent, periodQuery } from './metricsApi'

const now = new Date('2026-12-15T12:00:00Z')

describe('periodQuery', () => {
  it('goes back N days from now for a preset', () => {
    expect(periodQuery({ preset: '30', from: '', to: '' }, now)).toBe(
      '?from=2026-11-15T12%3A00%3A00.000Z&to=2026-12-15T12%3A00%3A00.000Z',
    )
  })

  it('sends nothing for the whole history', () => {
    expect(periodQuery({ preset: 'all', from: '', to: '' }, now)).toBe('')
  })

  it('includes the last day of a custom period', () => {
    expect(periodQuery({ preset: 'custom', from: '2026-12-01', to: '2026-12-10' }, now)).toBe(
      '?from=2026-12-01T00%3A00%3A00Z&to=2026-12-11T00%3A00%3A00.000Z',
    )
  })

  it('ignores an empty custom date', () => {
    expect(periodQuery({ preset: 'custom', from: '2026-12-01', to: '' }, now)).toBe(
      '?from=2026-12-01T00%3A00%3A00Z',
    )
  })
})

describe('formatHours', () => {
  it.each([
    [null, '—'],
    [0.5, '< 1 h'],
    [6, '6 h'],
    [6.25, '6,3 h'],
    [72, '3 j'],
  ])('formats %s', (hours, expected) => {
    expect(formatHours(hours)).toBe(expected)
  })
})

it('formats a percentage', () => {
  expect(formatPercent(66.7)).toBe('66,7 %')
  expect(formatPercent(null)).toBe('—')
})
