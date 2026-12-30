import { act, render, screen } from '@testing-library/react'
import { afterEach, expect, it, vi } from 'vitest'
import { Reveal } from './Reveal'

afterEach(() => vi.unstubAllGlobals())

it('shows its content once it is scrolled into view', () => {
  let scrollIntoView: (entries: { isIntersecting: boolean }[]) => void = () => {}
  const disconnect = vi.fn<() => void>()
  vi.stubGlobal(
    'IntersectionObserver',
    class {
      constructor(callback: typeof scrollIntoView) {
        scrollIntoView = callback
      }
      observe = vi.fn<() => void>()
      disconnect = disconnect
    },
  )
  render(<Reveal>Bonjour</Reveal>)
  const block = screen.getByText('Bonjour')
  expect(block).toHaveAttribute('data-shown', 'false')

  act(() => scrollIntoView([{ isIntersecting: false }]))
  expect(block).toHaveAttribute('data-shown', 'false')

  act(() => scrollIntoView([{ isIntersecting: true }]))
  expect(block).toHaveAttribute('data-shown', 'true')
  expect(disconnect).toHaveBeenCalled()
})

it('shows its content at once in a browser that cannot watch the scroll', () => {
  vi.stubGlobal('IntersectionObserver', undefined)
  Reflect.deleteProperty(window, 'IntersectionObserver')
  render(<Reveal>Bonjour</Reveal>)
  expect(screen.getByText('Bonjour')).toHaveAttribute('data-shown', 'true')
})
