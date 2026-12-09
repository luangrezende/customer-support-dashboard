import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createDefaultQuery } from '@/lib/ticketQuery'
import { deferred, json, makeSummary, page, problem, recorded } from '@/test/fixtures'
import { useTicketsStore } from './tickets'
import { useToastStore } from './toasts'

describe('tickets store', () => {
  const fetchMock = vi.fn()

  beforeEach(() => {
    setActivePinia(createPinia())
    fetchMock.mockReset()
    vi.stubGlobal('fetch', fetchMock)
  })

  it('loads the first page for the default query', async () => {
    const store = useTicketsStore()
    fetchMock.mockResolvedValueOnce(json(page([makeSummary(), makeSummary({ id: 1002 })], { total: 40 })))

    await store.setQuery(createDefaultQuery())

    expect(recorded(fetchMock.mock.calls[0]!).url).toBe('/api/tickets')
    expect(store.status).toBe('ready')
    expect(store.items.map((ticket) => ticket.id)).toEqual([1001, 1002])
    expect(store.total).toBe(40)
    expect(store.pageCount).toBe(2)
  })

  it('refetches with the new filters and clears the selection when the query changes', async () => {
    const store = useTicketsStore()
    fetchMock.mockResolvedValueOnce(json(page([makeSummary()])))
    await store.setQuery(createDefaultQuery())
    store.toggleSelected(1001)

    fetchMock.mockResolvedValueOnce(json(page([])))
    await store.setQuery({ ...createDefaultQuery(), status: ['Open', 'InProgress'], q: 'login' })

    expect(recorded(fetchMock.mock.calls[1]!).url).toBe('/api/tickets?status=Open&status=InProgress&q=login')
    expect(store.selectedCount).toBe(0)
    expect(store.items).toEqual([])
  })

  it('does not refetch when the query is unchanged', async () => {
    const store = useTicketsStore()
    fetchMock.mockResolvedValueOnce(json(page([makeSummary()])))
    await store.setQuery(createDefaultQuery())

    await store.setQuery(createDefaultQuery())

    expect(fetchMock).toHaveBeenCalledTimes(1)
  })

  it('keeps the newest result when responses arrive out of order', async () => {
    const store = useTicketsStore()
    const slow = deferred<Response>()
    fetchMock.mockImplementationOnce((_url: string, init: RequestInit) => {
      init.signal?.addEventListener('abort', () => slow.reject(new DOMException('Aborted', 'AbortError')))
      return slow.promise
    })
    fetchMock.mockResolvedValueOnce(json(page([makeSummary({ id: 2002 })])))

    const first = store.setQuery({ ...createDefaultQuery(), q: 'slow' })
    await store.setQuery({ ...createDefaultQuery(), q: 'fast' })
    await first

    expect(store.items.map((ticket) => ticket.id)).toEqual([2002])
    expect(store.status).toBe('ready')
  })

  it('exposes the error so the view can offer a retry', async () => {
    const store = useTicketsStore()
    fetchMock.mockResolvedValueOnce(problem(500, { title: 'Server error', code: 'INTERNAL_ERROR', traceId: 't-1' }))

    await store.setQuery(createDefaultQuery())

    expect(store.status).toBe('error')
    expect(store.error?.code).toBe('INTERNAL_ERROR')

    fetchMock.mockResolvedValueOnce(json(page([makeSummary()])))
    await store.load()
    expect(store.status).toBe('ready')
  })

  it('applies a bulk change to the selection and refreshes the page and overview', async () => {
    const store = useTicketsStore()
    fetchMock.mockResolvedValueOnce(json(page([makeSummary(), makeSummary({ id: 1002 })])))
    await store.setQuery(createDefaultQuery())
    store.setPageSelected(true)

    fetchMock.mockImplementation((url: string) => {
      if (url === '/api/tickets/bulk') return Promise.resolve(json({ updated: 2 }))
      if (url === '/api/tickets/overview') return Promise.resolve(json({ open: 0 }))
      return Promise.resolve(json(page([makeSummary({ status: 'Resolved' })])))
    })
    const applied = await store.bulkUpdate({ status: 'Resolved' })

    const bulkCall = fetchMock.mock.calls.map((call) => recorded(call)).find((call) => call.url === '/api/tickets/bulk')
    expect(applied).toBe(true)
    expect(bulkCall?.body).toEqual({ ids: [1001, 1002], status: 'Resolved' })
    expect(useToastStore().toasts.at(-1)?.message).toBe('Updated 2 tickets.')
    expect(store.items[0]?.status).toBe('Resolved')
    expect([...store.selectedIds]).toEqual([1001])
  })
})
