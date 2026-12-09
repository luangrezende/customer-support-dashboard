import { describe, expect, it, vi } from 'vitest'
import { useDiscardGuard } from './useDiscardGuard'

describe('useDiscardGuard', () => {
  it('closes an unchanged form straight away', () => {
    const close = vi.fn()
    const guard = useDiscardGuard(() => false)

    guard.request(close)

    expect(close).toHaveBeenCalledOnce()
    expect(guard.confirming.value).toBe(false)
  })

  it('asks before discarding a changed draft and closes only on Discard', () => {
    const close = vi.fn()
    const guard = useDiscardGuard(() => true)

    guard.request(close)
    expect(guard.confirming.value).toBe(true)
    expect(close).not.toHaveBeenCalled()

    guard.discard()
    expect(close).toHaveBeenCalledOnce()
    expect(guard.confirming.value).toBe(false)
  })

  it('keeps the draft when the user chooses to keep editing', () => {
    const close = vi.fn()
    const guard = useDiscardGuard(() => true)

    guard.request(close)
    guard.keepEditing()
    guard.discard()

    expect(close).not.toHaveBeenCalled()
  })
})
