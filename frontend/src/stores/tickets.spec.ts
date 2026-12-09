import { createPinia, setActivePinia } from 'pinia'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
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

  afterEach(() => {
    vi.useRealTimers()
  })

  const listCalls = () =>
    fetchMock.mock.calls.filter((call) => {
      const { method, url } = recorded(call)
      return method === 'GET' && (url === '/api/tickets' || url.startsWith('/api/tickets?'))
    })
  const overviewCalls = () => fetchMock.mock.calls.filter((call) => recorded(call).url === '/api/tickets/overview')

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
    vi.useFakeTimers()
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
    const toast = useToastStore().toasts.at(-1)
    expect(toast).toMatchObject({ message: '2 tickets unassigned.', tone: 'success' })
    expect(toast).not.toHaveProperty('action')
  })

  describe('undoing a bulk change', () => {
    async function bulkResolveThree() {
      const store = useTicketsStore()
      fetchMock.mockResolvedValueOnce(
        json(
          page([
            makeSummary({ id: 1001, status: 'Open', version: 3 }),
            makeSummary({ id: 1002, status: 'InProgress', version: 7 }),
            makeSummary({ id: 1003, status: 'Open', version: 5 }),
          ]),
        ),
      )
      await store.setQuery(createDefaultQuery())
      store.setPageSelected(true)
      fetchMock.mockImplementation((url: string) =>
        Promise.resolve(
          url === '/api/tickets/bulk'
            ? json({
                updated: [
                  makeSummary({ id: 1001, status: 'Resolved', version: 4 }),
                  makeSummary({ id: 1002, status: 'Resolved', version: 8 }),
                  makeSummary({ id: 1003, status: 'Resolved', version: 6 }),
                ],
              })
            : json({ open: 0 }),
        ),
      )
      vi.useFakeTimers()
      await store.bulkUpdate({ status: 'Resolved' })
      fetchMock.mockClear()
      return store
    }

    const bulkBodies = () =>
      fetchMock.mock.calls.map((call) => recorded(call)).filter((call) => call.url === '/api/tickets/bulk').map((call) => call.body)

    it('offers Undo on the success toast', async () => {
      await bulkResolveThree()

      expect(useToastStore().toasts.at(-1)?.action?.label).toBe('Undo')
    })

    it('restores each ticket to its previous status, one request per value, with the versions the change returned', async () => {
      await bulkResolveThree()
      fetchMock.mockImplementation((url: string, init?: RequestInit) =>
        Promise.resolve(
          url === '/api/tickets/bulk'
            ? json({
                updated: (JSON.parse(String(init?.body)) as { items: { id: number }[]; status: 'Open' | 'InProgress' }).items.map(
                  ({ id }, index) => makeSummary({ id, status: JSON.parse(String(init?.body)).status, version: 20 + index }),
                ),
              })
            : json({ open: 0 }),
        ),
      )

      useToastStore().toasts.at(-1)?.action?.run()
      await vi.advanceTimersByTimeAsync(0)

      expect(bulkBodies()).toEqual([
        {
          items: [
            { id: 1001, version: 4 },
            { id: 1003, version: 6 },
          ],
          status: 'Open',
        },
        { items: [{ id: 1002, version: 8 }], status: 'InProgress' },
      ])
      expect(useToastStore().toasts.at(-1)).toMatchObject({ tone: 'success', message: 'Undone: 3 tickets back to the previous status.' })
    })

    it('says what is left undone when a ticket changed in the meantime', async () => {
      await bulkResolveThree()
      fetchMock.mockImplementation((url: string) =>
        Promise.resolve(
          url === '/api/tickets/bulk'
            ? problem(409, { code: 'TICKET_VERSION_CONFLICT', title: 'Conflict', conflicts: [1003] })
            : json({ open: 0 }),
        ),
      )

      useToastStore().toasts.at(-1)?.action?.run()
      await vi.advanceTimersByTimeAsync(0)

      expect(useToastStore().toasts.at(-1)).toMatchObject({
        tone: 'error',
        message: 'Could not undo: #1003 changed since the list loaded. Nothing was restored.',
      })
    })

    it('offers nothing to undo when no ticket held a different value', async () => {
      const store = useTicketsStore()
      fetchMock.mockResolvedValueOnce(json(page([makeSummary({ id: 1001, status: 'Closed' })])))
      await store.setQuery(createDefaultQuery())
      store.setPageSelected(true)
      fetchMock.mockImplementation((url: string) =>
        Promise.resolve(url === '/api/tickets/bulk' ? json({ updated: [makeSummary({ id: 1001, status: 'Closed', version: 2 })] }) : json({ open: 0 })),
      )
      vi.useFakeTimers()

      await store.bulkUpdate({ status: 'Closed' })

      expect(useToastStore().toasts.at(-1)?.action).toBeUndefined()
    })
  })

  describe('refetch after a write', () => {
    async function loadOpenTickets() {
      const store = useTicketsStore()
      fetchMock.mockResolvedValueOnce(json(page([makeSummary(), makeSummary({ id: 1002 })])))
      await store.setQuery({ ...createDefaultQuery(), status: ['Open'] })
      vi.useFakeTimers()
      fetchMock.mockClear()
      return store
    }

    it('refetches the list and the overview after a bulk change, so rows leaving the filter go', async () => {
      const store = await loadOpenTickets()
      store.setPageSelected(true)
      fetchMock.mockImplementation((url: string) => {
        if (url === '/api/tickets/bulk') {
          return Promise.resolve(
            json({ updated: [makeSummary({ status: 'Closed', version: 2 }), makeSummary({ id: 1002, status: 'Closed', version: 2 })] }),
          )
        }
        return Promise.resolve(url === '/api/tickets/overview' ? json({ open: 0 }) : json(page([], { total: 0 })))
      })

      await store.bulkUpdate({ status: 'Closed' })
      expect(store.items.map((ticket) => ticket.status)).toEqual(['Closed', 'Closed'])
      expect(listCalls()).toHaveLength(0)

      await vi.advanceTimersByTimeAsync(250)

      expect(listCalls()).toHaveLength(1)
      expect(recorded(listCalls()[0]!).url).toBe('/api/tickets?status=Open')
      expect(overviewCalls()).toHaveLength(1)
      expect(store.items).toEqual([])
      expect(store.total).toBe(0)
      expect(store.status).toBe('ready')
    })

    it('does not flash the loading state while refetching', async () => {
      const store = await loadOpenTickets()
      const response = deferred<Response>()
      fetchMock.mockReturnValueOnce(response.promise).mockResolvedValue(json({ open: 1 }))

      const settle = store.startWrite()
      settle(true)
      await vi.advanceTimersByTimeAsync(250)

      expect(store.status).toBe('ready')
      response.resolve(json(page([makeSummary()])))
      await vi.advanceTimersByTimeAsync(0)
      expect(store.items.map((ticket) => ticket.id)).toEqual([1001])
    })

    it('waits for the last pending write and refetches once', async () => {
      const store = await loadOpenTickets()
      fetchMock.mockImplementation((url: string) =>
        Promise.resolve(url === '/api/tickets/overview' ? json({ open: 0 }) : json(page([makeSummary()]))),
      )

      const first = store.startWrite()
      const second = store.startWrite()
      first(true)
      await vi.advanceTimersByTimeAsync(1000)
      expect(listCalls()).toHaveLength(0)

      second(true)
      await vi.advanceTimersByTimeAsync(249)
      expect(listCalls()).toHaveLength(0)
      await vi.advanceTimersByTimeAsync(1)
      expect(listCalls()).toHaveLength(1)
      expect(overviewCalls()).toHaveLength(1)
    })

    it('does not refetch after a write that changed nothing', async () => {
      const store = await loadOpenTickets()

      store.startWrite()(false)
      await vi.advanceTimersByTimeAsync(1000)

      expect(fetchMock).not.toHaveBeenCalled()
    })

    it('keeps a refetch from being overwritten by an older response', async () => {
      const store = await loadOpenTickets()
      const older = deferred<Response>()
      fetchMock.mockReturnValueOnce(older.promise).mockResolvedValueOnce(json(page([makeSummary({ id: 2002 })])))
      fetchMock.mockResolvedValue(json({ open: 0 }))

      const load = store.load({ quiet: true })
      await store.load({ quiet: true })
      older.resolve(json(page([makeSummary({ id: 1001 })])))
      await load

      expect(store.items.map((ticket) => ticket.id)).toEqual([2002])
    })

    it('refetches after a created ticket', async () => {
      const store = await loadOpenTickets()
      fetchMock.mockImplementation((url: string, init?: RequestInit) => {
        if (init?.method === 'POST') return Promise.resolve(json({ ...makeSummary({ id: 1003 }), description: 'x', comments: [], history: [] }, 201))
        return Promise.resolve(url === '/api/tickets/overview' ? json({ open: 3 }) : json(page([makeSummary({ id: 1003 })])))
      })

      const result = await store.create({ title: 'New one', description: 'x', customerName: 'Ana', priority: 'Low' })
      await vi.advanceTimersByTimeAsync(250)

      expect(result.ok).toBe(true)
      expect(listCalls()).toHaveLength(1)
      expect(store.items.map((ticket) => ticket.id)).toEqual([1003])
    })
  })

  describe('periodic refresh', () => {
    async function ready() {
      const store = useTicketsStore()
      fetchMock.mockResolvedValueOnce(json(page([makeSummary()])))
      await store.setQuery(createDefaultQuery())
      fetchMock.mockReset()
      fetchMock.mockImplementation((url: string) =>
        Promise.resolve(url === '/api/tickets/overview' ? json({ open: 0 }) : json(page([makeSummary()]))),
      )
      return store
    }

    function setVisibility(value: DocumentVisibilityState): void {
      Object.defineProperty(document, 'visibilityState', { value, configurable: true })
    }

    afterEach(() => setVisibility('visible'))

    it('refetches the list and the overview when idle', async () => {
      const store = await ready()

      await store.refreshIfIdle()

      expect(listCalls()).toHaveLength(1)
      expect(overviewCalls()).toHaveLength(1)
      expect(store.refreshedAt).not.toBeNull()
    })

    it('pauses in a hidden tab', async () => {
      const store = await ready()
      setVisibility('hidden')

      await store.refreshIfIdle()

      expect(fetchMock).not.toHaveBeenCalled()
    })

    it('pauses while a write is in flight', async () => {
      const store = await ready()
      const settle = store.startWrite()

      await store.refreshIfIdle()
      expect(fetchMock).not.toHaveBeenCalled()

      settle(false)
      await store.refreshIfIdle()
      expect(listCalls()).toHaveLength(1)
    })

    it('pauses while a dialog or a dirty form holds it', async () => {
      const store = await ready()
      const release = store.holdRefresh()

      await store.refreshIfIdle()
      expect(fetchMock).not.toHaveBeenCalled()

      release()
      release()
      await store.refreshIfIdle()
      expect(listCalls()).toHaveLength(1)
    })

    it('keeps the rows and stays quiet when a refresh fails', async () => {
      const store = await ready()
      fetchMock.mockReset()
      fetchMock.mockResolvedValue(problem(500, { title: 'Server error', code: 'INTERNAL_ERROR' }))

      await store.refreshIfIdle()

      expect(store.status).toBe('ready')
      expect(store.items).toHaveLength(1)
    })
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
    vi.useFakeTimers()
    const applied = await store.bulkUpdate({ status: 'Closed' })
    await vi.advanceTimersByTimeAsync(250)

    expect(applied).toBe(false)
    expect(store.items[0]?.version).toBe(2)
    expect(useToastStore().toasts.at(-1)?.message).toContain('#1002 changed since the list loaded')
  })
  describe('remove', () => {
    const respond = (deleteResponse: () => Response) =>
      fetchMock.mockImplementation((url: string, init?: RequestInit) =>
        Promise.resolve(
          init?.method === 'DELETE'
            ? deleteResponse()
            : url === '/api/tickets/overview'
              ? json({ open: 0 })
              : json(page([makeSummary({ id: 1002 })])),
        ),
      )

    it('deletes the version in the row, drops the row and refetches once', async () => {
      const store = useTicketsStore()
      fetchMock.mockResolvedValueOnce(json(page([makeSummary({ version: 3 }), makeSummary({ id: 1002 })])))
      await store.setQuery(createDefaultQuery())
      respond(() => new Response(null, { status: 204 }))
      vi.useFakeTimers()

      const removed = await store.remove(store.items[0]!)

      expect(removed).toBe(true)
      expect(recorded(fetchMock.mock.calls[1]!)).toMatchObject({ method: 'DELETE', url: '/api/tickets/1001?version=3' })
      expect(store.items.map((ticket) => ticket.id)).toEqual([1002])
      expect(useToastStore().toasts.at(-1)?.message).toBe('Ticket #1001 deleted.')

      await vi.advanceTimersByTimeAsync(250)
      expect(listCalls()).toHaveLength(2)
      expect(overviewCalls()).toHaveLength(1)
    })

    it('keeps the row, explains the conflict and refetches when the ticket changed', async () => {
      const store = useTicketsStore()
      fetchMock.mockResolvedValueOnce(json(page([makeSummary()])))
      await store.setQuery(createDefaultQuery())
      respond(() => problem(409, { code: 'TICKET_VERSION_CONFLICT', title: 'Conflict' }))
      vi.useFakeTimers()

      const removed = await store.remove(store.items[0]!)
      await vi.advanceTimersByTimeAsync(250)

      expect(removed).toBe(false)
      expect(useToastStore().toasts.at(-1)?.message).toBe('Ticket #1001 changed since the list loaded. Nothing was deleted.')
      expect(listCalls()).toHaveLength(2)
    })
  })

  it('reports an overview failure without dropping the numbers it already has', async () => {
    const store = useTicketsStore()
    fetchMock.mockResolvedValueOnce(json({ open: 4 }))
    await store.loadOverview()
    fetchMock.mockResolvedValueOnce(problem(500, { title: 'Server error' }))

    await store.loadOverview()

    expect(store.overviewStatus).toBe('error')
    expect(store.overview).toEqual({ open: 4 })
  })
})
