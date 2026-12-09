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

  it('ignores a stale overview response that resolves after a newer one', async () => {
    const store = useTicketsStore()
    const stale = deferred<Response>()
    fetchMock.mockReturnValueOnce(stale.promise).mockResolvedValueOnce(json({ open: 9 }))

    const first = store.loadOverview()
    await store.loadOverview()
    stale.resolve(json({ open: 1 }))
    await first

    expect(store.overview?.open).toBe(9)
  })

  it('sends the selected versions in a bulk change and replaces the rows it returns', async () => {
    const store = useTicketsStore()
    fetchMock.mockResolvedValueOnce(json(page([makeSummary({ version: 3 }), makeSummary({ id: 1002, version: 7 })])))
    await store.setQuery(createDefaultQuery())
    store.setPageSelected(true)

    fetchMock.mockImplementation((url: string) =>
      Promise.resolve(
        url === '/api/tickets/bulk'
          ? json({ updated: [makeSummary({ assignee: null, version: 4 }), makeSummary({ id: 1002, assignee: null, version: 8 })] })
          : json({ open: 0 }),
      ),
    )
    const applied = await store.bulkUpdate({ assignee: null })

    const bulkCall = fetchMock.mock.calls.map((call) => recorded(call)).find((call) => call.url === '/api/tickets/bulk')
    expect(applied).toBe(true)
    expect(bulkCall?.body).toEqual({
      items: [
        { id: 1001, version: 3 },
        { id: 1002, version: 7 },
      ],
      assignee: null,
    })
    expect(store.items.map((ticket) => ticket.version)).toEqual([4, 8])
    expect(useToastStore().toasts.at(-1)).toMatchObject({ message: '2 tickets unassigned.', action: { label: 'Undo' } })
  })

  it('names the conflicting tickets and refetches when a bulk change is rejected', async () => {
    const store = useTicketsStore()
    fetchMock.mockResolvedValueOnce(json(page([makeSummary(), makeSummary({ id: 1002 })])))
    await store.setQuery(createDefaultQuery())
    store.setPageSelected(true)

    fetchMock.mockImplementation((url: string) =>
      Promise.resolve(
        url === '/api/tickets/bulk'
          ? problem(409, { code: 'TICKET_VERSION_CONFLICT', title: 'Conflict', conflicts: [1002] })
          : url === '/api/tickets/overview'
            ? json({ open: 0 })
            : json(page([makeSummary({ version: 2 })])),
      ),
    )
    const applied = await store.bulkUpdate({ status: 'Closed' })
    await vi.waitFor(() => expect(store.items[0]?.version).toBe(2))

    expect(applied).toBe(false)
    expect(useToastStore().toasts.at(-1)?.message).toContain('#1002 changed since the list loaded')
  })

  describe('bulk undo', () => {
    async function closeTwoTickets() {
      const store = useTicketsStore()
      fetchMock.mockResolvedValueOnce(
        json(page([makeSummary({ status: 'Open', version: 3 }), makeSummary({ id: 1002, status: 'InProgress', version: 7 })])),
      )
      await store.setQuery(createDefaultQuery())
      store.setPageSelected(true)
      fetchMock.mockImplementation((url: string) =>
        Promise.resolve(
          url === '/api/tickets/bulk'
            ? json({ updated: [makeSummary({ status: 'Closed', version: 4 }), makeSummary({ id: 1002, status: 'Closed', version: 8 })] })
            : json({ open: 0 }),
        ),
      )
      await store.bulkUpdate({ status: 'Closed' })
      fetchMock.mockReset()
      return { store, toasts: useToastStore() }
    }

    it('restores each ticket to its own previous value using the versions the change returned', async () => {
      const { store, toasts } = await closeTwoTickets()
      fetchMock.mockImplementation((url: string, init: RequestInit) => {
        if (url !== '/api/tickets/bulk') return Promise.resolve(json({ open: 0 }))
        const body = JSON.parse(String(init.body)) as { items: { id: number; version: number }[]; status: 'Open' }
        return Promise.resolve(
          json({ updated: body.items.map(({ id, version }) => makeSummary({ id, status: body.status, version: version + 1 })) }),
        )
      })

      toasts.runAction(toasts.toasts.at(-1)!)
      await vi.waitFor(() => expect(toasts.toasts.at(-1)?.message).toBe('Bulk change undone.'))

      const bulkBodies = fetchMock.mock.calls.map((call) => recorded(call)).filter((call) => call.url === '/api/tickets/bulk')
      expect(bulkBodies.map((call) => call.body)).toEqual([
        { items: [{ id: 1001, version: 4 }], status: 'Open' },
        { items: [{ id: 1002, version: 8 }], status: 'InProgress' },
      ])
      expect(store.items.map((ticket) => ticket.status)).toEqual(['Open', 'InProgress'])
    })

    it('keeps the current values and says so when a ticket changed before the undo', async () => {
      const { toasts } = await closeTwoTickets()
      fetchMock.mockImplementation((url: string) =>
        Promise.resolve(
          url === '/api/tickets/bulk'
            ? problem(409, { code: 'TICKET_VERSION_CONFLICT', title: 'Conflict', conflicts: [1001] })
            : url === '/api/tickets/overview'
              ? json({ open: 0 })
              : json(page([makeSummary({ status: 'Resolved', version: 9 })])),
        ),
      )

      toasts.runAction(toasts.toasts.at(-1)!)
      await vi.waitFor(() => expect(toasts.toasts.at(-1)?.tone).toBe('error'))

      expect(toasts.toasts.at(-1)?.message).toBe(
        'Could not undo: #1001 changed since the list loaded. Their current values were kept.',
      )
    })
  })
})
