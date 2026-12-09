import { createPinia, setActivePinia } from 'pinia'
import { effectScope } from 'vue'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createDefaultQuery } from '@/lib/ticketQuery'
import { json, makeSummary, page, recorded } from '@/test/fixtures'
import { useTicketsStore } from '@/stores/tickets'
import { AUTO_REFRESH_MS, useAutoRefresh } from './useAutoRefresh'

describe('useAutoRefresh', () => {
  const fetchMock = vi.fn()
  let scope = effectScope()

  const listCalls = () => fetchMock.mock.calls.filter((call) => recorded(call).url === '/api/tickets')
  const setVisibility = (value: DocumentVisibilityState) =>
    Object.defineProperty(document, 'visibilityState', { value, configurable: true })

  beforeEach(async () => {
    setActivePinia(createPinia())
    fetchMock.mockReset()
    vi.stubGlobal('fetch', fetchMock)
    fetchMock.mockImplementation((url: string) =>
      Promise.resolve(url === '/api/tickets/overview' ? json({ open: 0 }) : json(page([makeSummary()]))),
    )
    await useTicketsStore().setQuery(createDefaultQuery())
    fetchMock.mockClear()
    vi.useFakeTimers()
    scope = effectScope()
    scope.run(() => useAutoRefresh())
  })

  afterEach(() => {
    scope.stop()
    vi.useRealTimers()
    setVisibility('visible')
  })

  it('refetches every minute while the tab is visible', async () => {
    await vi.advanceTimersByTimeAsync(AUTO_REFRESH_MS - 1)
    expect(listCalls()).toHaveLength(0)

    await vi.advanceTimersByTimeAsync(1)
    expect(listCalls()).toHaveLength(1)

    await vi.advanceTimersByTimeAsync(AUTO_REFRESH_MS)
    expect(listCalls()).toHaveLength(2)
  })

  it('skips the tick in a hidden tab and refetches at once when it becomes visible', async () => {
    setVisibility('hidden')
    await vi.advanceTimersByTimeAsync(AUTO_REFRESH_MS * 2)
    expect(fetchMock).not.toHaveBeenCalled()

    setVisibility('visible')
    document.dispatchEvent(new Event('visibilitychange'))
    await vi.advanceTimersByTimeAsync(0)
    expect(listCalls()).toHaveLength(1)
  })

  it('does not refetch while a write is in flight', async () => {
    const settle = useTicketsStore().startWrite()
    await vi.advanceTimersByTimeAsync(AUTO_REFRESH_MS)
    expect(fetchMock).not.toHaveBeenCalled()

    settle(false)
    await vi.advanceTimersByTimeAsync(AUTO_REFRESH_MS)
    expect(listCalls()).toHaveLength(1)
  })

  it('stops with its scope', async () => {
    scope.stop()
    document.dispatchEvent(new Event('visibilitychange'))
    await vi.advanceTimersByTimeAsync(AUTO_REFRESH_MS * 2)
    expect(fetchMock).not.toHaveBeenCalled()
  })
})
