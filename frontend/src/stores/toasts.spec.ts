import { createPinia, setActivePinia } from 'pinia'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { useToastStore } from './toasts'

describe('toast store', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    vi.useFakeTimers()
  })

  afterEach(() => {
    vi.useRealTimers()
  })

  it('dismisses a success toast after a few seconds', () => {
    const store = useToastStore()
    store.success('Saved.')

    vi.advanceTimersByTime(3999)
    expect(store.toasts).toHaveLength(1)
    vi.advanceTimersByTime(1)
    expect(store.toasts).toHaveLength(0)
  })

  it('keeps an error toast until it is dismissed', () => {
    const store = useToastStore()
    store.error('Could not save.')

    vi.advanceTimersByTime(10 * 60_000)
    expect(store.toasts).toHaveLength(1)

    store.dismiss(store.toasts[0]!.id)
    expect(store.toasts).toHaveLength(0)
  })

  it('pauses the countdown while the pointer is over a toast and resumes with the time left', () => {
    const store = useToastStore()
    store.success('Saved.')
    const { id } = store.toasts[0]!

    vi.advanceTimersByTime(3000)
    store.hold(id, 'pointer')
    vi.advanceTimersByTime(60_000)
    expect(store.toasts).toHaveLength(1)

    store.release(id, 'pointer')
    vi.advanceTimersByTime(999)
    expect(store.toasts).toHaveLength(1)
    vi.advanceTimersByTime(1)
    expect(store.toasts).toHaveLength(0)
  })

  it('stays paused until both hover and focus have let go', () => {
    const store = useToastStore()
    store.info('Heads up.')
    const { id } = store.toasts[0]!

    store.hold(id, 'pointer')
    store.hold(id, 'focus')
    store.release(id, 'pointer')
    vi.advanceTimersByTime(60_000)
    expect(store.toasts).toHaveLength(1)

    store.release(id, 'focus')
    vi.advanceTimersByTime(6000)
    expect(store.toasts).toHaveLength(0)
  })

  it('gives a toast with an action more time to be reached', () => {
    const store = useToastStore()
    store.success('3 tickets updated.', { action: { label: 'Undo', run: () => {} } })

    vi.advanceTimersByTime(9999)
    expect(store.toasts).toHaveLength(1)
    expect(store.toasts[0]?.action?.label).toBe('Undo')
    vi.advanceTimersByTime(1)
    expect(store.toasts).toHaveLength(0)
  })

  it('does not let a toast pushed out by newer ones dismiss anything later', () => {
    const store = useToastStore()
    for (let n = 1; n <= 5; n++) store.success(`Saved ${n}.`)
    expect(store.toasts.map((toast) => toast.message)).toEqual(['Saved 2.', 'Saved 3.', 'Saved 4.', 'Saved 5.'])

    vi.advanceTimersByTime(4000)
    expect(store.toasts).toHaveLength(0)
  })
})
