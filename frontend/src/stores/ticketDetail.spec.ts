import { createPinia, setActivePinia } from 'pinia'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createDefaultQuery } from '@/lib/ticketQuery'
import { deferred, json, makeDetail, makeSummary, page, problem, recorded } from '@/test/fixtures'
import { useTicketDetailStore } from './ticketDetail'
import { useTicketsStore } from './tickets'
import { useToastStore } from './toasts'

describe('ticket detail store', () => {
  const fetchMock = vi.fn()

  const listCalls = () =>
    fetchMock.mock.calls.filter((call) => recorded(call).method === 'GET' && recorded(call).url === '/api/tickets')
  const overviewCalls = () => fetchMock.mock.calls.filter((call) => recorded(call).url === '/api/tickets/overview')

  beforeEach(async () => {
    setActivePinia(createPinia())
    fetchMock.mockReset()
    vi.stubGlobal('fetch', fetchMock)

    fetchMock.mockResolvedValueOnce(json(page([makeSummary(), makeSummary({ id: 1002, version: 4 })])))
    await useTicketsStore().setQuery(createDefaultQuery())
    fetchMock.mockResolvedValueOnce(json(makeDetail()))
    await useTicketDetailStore().open(1001)
    fetchMock.mockClear()
    vi.useFakeTimers()
  })

  afterEach(() => {
    vi.useRealTimers()
  })

  it('shows an optimistic change at once and keeps the server copy on success', async () => {
    const detail = useTicketDetailStore()
    const list = useTicketsStore()
    const response = deferred<Response>()
    fetchMock.mockReturnValueOnce(response.promise)

    const saved = detail.save({ status: 'InProgress' }, { optimistic: true })
    await Promise.resolve()

    expect(detail.ticket?.status).toBe('InProgress')
    expect(list.items[0]?.status).toBe('InProgress')
    expect(detail.saving).toBe(true)

    response.resolve(json(makeDetail({ status: 'InProgress', version: 2 })))
    await expect(saved).resolves.toEqual({ ok: true })

    expect(recorded(fetchMock.mock.calls[0]!)).toMatchObject({
      method: 'PATCH',
      url: '/api/tickets/1001',
      body: { version: 1, status: 'InProgress' },
    })
    expect(detail.ticket?.version).toBe(2)
    expect(list.items[0]?.version).toBe(2)
    expect(detail.saving).toBe(false)
  })

  it('sends null, never an empty string, to unassign', async () => {
    const detail = useTicketDetailStore()
    fetchMock.mockResolvedValueOnce(json(makeDetail({ version: 2 })))

    await detail.save({ assignee: null }, { optimistic: true })

    expect(recorded(fetchMock.mock.calls[0]!).body).toEqual({ version: 1, assignee: null })
  })

  it('sends null to clear a customer name and drops it from the shown ticket', async () => {
    const detail = useTicketDetailStore()
    fetchMock.mockResolvedValueOnce(json(makeDetail({ customerName: null, version: 2 })))

    await detail.save({ customerName: null }, { optimistic: false })

    expect(recorded(fetchMock.mock.calls[0]!).body).toEqual({ version: 1, customerName: null })
    expect(detail.ticket?.customerName).toBeNull()
  })

  it('rolls back the field and the list row when the save fails', async () => {
    const detail = useTicketDetailStore()
    const list = useTicketsStore()
    fetchMock.mockResolvedValueOnce(problem(500, { title: 'Server error', code: 'INTERNAL_ERROR' }))

    const result = await detail.save({ priority: 'Low', assignee: 'Ben Carter' }, { optimistic: true })

    expect(result.ok).toBe(false)
    expect(detail.ticket).toMatchObject({ priority: 'High', assignee: null })
    expect(list.items[0]).toMatchObject({ priority: 'High', assignee: null })
    expect(useToastStore().toasts.at(-1)?.tone).toBe('error')
  })

  describe('list refetch after a write', () => {
    function serveFreshList() {
      fetchMock.mockImplementation((url: string, init?: RequestInit) => {
        if (init?.method === 'PATCH') return Promise.resolve(json(makeDetail({ status: 'Resolved', version: 2 })))
        if (url === '/api/tickets/overview') return Promise.resolve(json({ open: 0 }))
        return Promise.resolve(json(page([makeSummary({ id: 1002, version: 4 })])))
      })
    }

    it('refetches the list and the overview once the write settles, so the row can leave the filter', async () => {
      const detail = useTicketDetailStore()
      const list = useTicketsStore()
      serveFreshList()

      await detail.save({ status: 'Resolved' }, { optimistic: true })
      expect(list.items[0]).toMatchObject({ id: 1001, status: 'Resolved' })
      expect(listCalls()).toHaveLength(0)

      await vi.advanceTimersByTimeAsync(250)

      expect(listCalls()).toHaveLength(1)
      expect(overviewCalls()).toHaveLength(1)
      expect(list.items.map((row) => row.id)).toEqual([1002])
    })

    it('refetches after a rolled-back change too, so the list shows what the server has', async () => {
      const detail = useTicketDetailStore()
      fetchMock.mockImplementation((url: string, init?: RequestInit) =>
        Promise.resolve(
          init?.method === 'PATCH'
            ? problem(500, { title: 'Server error', code: 'INTERNAL_ERROR' })
            : url === '/api/tickets/overview'
              ? json({ open: 0 })
              : json(page([makeSummary()])),
        ),
      )

      await detail.save({ priority: 'Low' }, { optimistic: true })
      await vi.advanceTimersByTimeAsync(250)

      expect(listCalls()).toHaveLength(1)
    })

    it('does not refetch when an edit form save is rejected as invalid', async () => {
      const detail = useTicketDetailStore()
      fetchMock.mockResolvedValueOnce(problem(400, { code: 'VALIDATION_FAILED', title: 'Invalid' }))

      await detail.save({ title: 'Hi' }, { optimistic: false })
      await vi.advanceTimersByTimeAsync(1000)

      expect(fetchMock).toHaveBeenCalledTimes(1)
    })
  })

  describe('one write per ticket', () => {
    it('locks the ticket while a write is pending and refuses a second one', async () => {
      const detail = useTicketDetailStore()
      const first = deferred<Response>()
      fetchMock.mockReturnValueOnce(first.promise)

      const saveStatus = detail.save({ status: 'InProgress' }, { optimistic: true })
      expect(detail.locked).toBe(true)

      const second = await detail.save({ priority: 'Low' }, { optimistic: true })
      expect(second.ok).toBe(false)
      expect(fetchMock).toHaveBeenCalledTimes(1)
      expect(detail.ticket?.priority).toBe('High')

      first.resolve(json(makeDetail({ status: 'InProgress', version: 2 })))
      await saveStatus
      expect(detail.locked).toBe(false)
    })

    it('sends the version of the confirmed ticket, advanced by its own responses', async () => {
      const detail = useTicketDetailStore()
      fetchMock
        .mockResolvedValueOnce(json(makeDetail({ status: 'InProgress', version: 2 })))
        .mockResolvedValueOnce(json(makeDetail({ status: 'InProgress', priority: 'Low', version: 3 })))

      await detail.save({ status: 'InProgress' }, { optimistic: true })
      await detail.save({ priority: 'Low' }, { optimistic: true })

      expect(fetchMock.mock.calls.map((call) => recorded(call).body)).toEqual([
        { version: 1, status: 'InProgress' },
        { version: 2, priority: 'Low' },
      ])
      expect(detail.ticket?.version).toBe(3)
    })

    it('rolls back the failed change and leaves the confirmed ticket as it was', async () => {
      const detail = useTicketDetailStore()
      fetchMock.mockResolvedValueOnce(problem(400, { title: 'Invalid', code: 'VALIDATION_FAILED' }))

      await detail.save({ category: 'Billing' }, { optimistic: true })

      expect(detail.ticket).toMatchObject({ category: 'Account', version: 1 })
      expect(detail.locked).toBe(false)
    })

    it('does not hold up a different ticket, and a late response still reaches its list row', async () => {
      const detail = useTicketDetailStore()
      const slow = deferred<Response>()
      fetchMock.mockReturnValueOnce(slow.promise)
      const pendingSave = detail.save({ status: 'Resolved' }, { optimistic: true })

      fetchMock.mockResolvedValueOnce(json(makeDetail({ id: 1002, version: 4 })))
      await detail.open(1002)
      expect(detail.locked).toBe(false)
      fetchMock.mockResolvedValueOnce(json(makeDetail({ id: 1002, priority: 'Low', version: 5 })))
      await detail.save({ priority: 'Low' }, { optimistic: true })

      expect(recorded(fetchMock.mock.calls[2]!)).toMatchObject({ url: '/api/tickets/1002', body: { version: 4 } })
      slow.resolve(json(makeDetail({ status: 'Resolved', version: 2 })))
      await pendingSave
      expect(useTicketsStore().items[0]).toMatchObject({ status: 'Resolved', version: 2 })
    })

    it('keeps a ticket locked when its drawer is reopened during a save', async () => {
      const detail = useTicketDetailStore()
      const slow = deferred<Response>()
      fetchMock.mockReturnValueOnce(slow.promise)
      const pendingSave = detail.save({ status: 'Resolved' }, { optimistic: true })
      detail.close()
      fetchMock.mockResolvedValueOnce(json(makeDetail()))
      await detail.open(1001)

      expect(detail.locked).toBe(true)
      slow.resolve(json(makeDetail({ status: 'Resolved', version: 2 })))
      await pendingSave
      expect(detail.locked).toBe(false)
      expect(detail.ticket).toMatchObject({ status: 'Resolved', version: 2 })
    })
  })

  describe('version conflict', () => {
    async function conflicted() {
      const detail = useTicketDetailStore()
      fetchMock.mockResolvedValueOnce(
        problem(409, { title: 'Conflict', code: 'TICKET_VERSION_CONFLICT', currentVersion: 5 }),
      )
      const result = await detail.save({ status: 'InProgress' }, { optimistic: true })
      return { detail, result }
    }

    it('rolls back the change and flags the conflict', async () => {
      const { detail, result } = await conflicted()

      expect(result).toMatchObject({ ok: false, error: { code: 'TICKET_VERSION_CONFLICT' } })
      expect(detail.conflict).toBe(true)
      expect(detail.ticket?.status).toBe('Open')
      expect(useTicketsStore().items[0]?.status).toBe('Open')
    })

    it('disables every kind of edit until the user reloads', async () => {
      const { detail } = await conflicted()
      detail.commentDraft = 'Still thinking'
      fetchMock.mockClear()

      expect(detail.locked).toBe(true)
      expect((await detail.save({ priority: 'Low' }, { optimistic: true })).ok).toBe(false)
      expect((await detail.save({ title: 'Edited' }, { optimistic: false })).ok).toBe(false)
      await expect(detail.addComment('Hello')).resolves.toBe(false)
      await expect(detail.remove()).resolves.toBe(false)

      expect(fetchMock).not.toHaveBeenCalled()
      expect(detail.commentDraft).toBe('Still thinking')
    })

    it('clears the conflict only after the fresh ticket has loaded', async () => {
      const { detail } = await conflicted()

      fetchMock.mockResolvedValueOnce(problem(500, { title: 'Server error', code: 'INTERNAL_ERROR' }))
      await detail.reload()
      expect(detail.conflict).toBe(true)
      expect(detail.ticket).toMatchObject({ status: 'Open', version: 1 })

      const slow = deferred<Response>()
      fetchMock.mockReturnValueOnce(slow.promise)
      const reloading = detail.reload()
      expect(detail.conflict).toBe(true)

      slow.resolve(json(makeDetail({ status: 'Resolved', version: 5 })))
      await reloading
      expect(detail.conflict).toBe(false)
      expect(detail.locked).toBe(false)
      expect(detail.ticket).toMatchObject({ status: 'Resolved', version: 5 })
      expect(useTicketsStore().items[0]).toMatchObject({ status: 'Resolved', version: 5 })
    })

    describe('what changed meanwhile', () => {
      const byAna = {
        id: 9,
        ticketId: 1001,
        at: '2026-03-10T10:00:00Z',
        actor: 'Ana Souza',
        kind: 'updated' as const,
        field: 'status',
        from: 'Open',
        to: 'Resolved',
      }

      it('tells what the teammate changed and offers the rejected inline change again', async () => {
        const { detail } = await conflicted()
        fetchMock.mockResolvedValueOnce(json(makeDetail({ status: 'Resolved', priority: 'Low', version: 5, history: [byAna] })))

        await detail.reload()

        expect(detail.notice).toEqual({
          text: 'Ana Souza changed Status to Resolved and Priority to Low.',
          retry: { status: 'InProgress' },
        })
      })

      it('offers nothing to apply again when the new version already has the value', async () => {
        const { detail } = await conflicted()
        fetchMock.mockResolvedValueOnce(json(makeDetail({ status: 'InProgress', version: 5, history: [byAna] })))

        await detail.reload()

        expect(detail.notice).toMatchObject({ text: 'Ana Souza changed Status to In progress.', retry: null })
      })

      it('does not offer to apply an edit-form save again, because the form keeps its text', async () => {
        const detail = useTicketDetailStore()
        fetchMock.mockResolvedValueOnce(problem(409, { title: 'Conflict', code: 'TICKET_VERSION_CONFLICT' }))
        await detail.save({ description: 'Mine' }, { optimistic: false })
        fetchMock.mockResolvedValueOnce(json(makeDetail({ title: 'Renamed', version: 5, history: [byAna] })))

        await detail.reload()

        expect(detail.notice).toMatchObject({ retry: null })
      })

      async function reloaded() {
        const { detail } = await conflicted()
        fetchMock.mockResolvedValueOnce(json(makeDetail({ status: 'Resolved', version: 5, history: [byAna] })))
        await detail.reload()
        expect(detail.notice).not.toBeNull()
        return detail
      }

      it('clears the notice when the user dismisses it', async () => {
        const detail = await reloaded()

        detail.dismissNotice()

        expect(detail.notice).toBeNull()
      })

      it('clears the notice when the next save succeeds', async () => {
        const detail = await reloaded()
        fetchMock.mockResolvedValueOnce(json(makeDetail({ status: 'InProgress', version: 6 })))

        await detail.save({ status: 'InProgress' }, { optimistic: true })

        expect(detail.notice).toBeNull()
      })
    })

    it('allows editing again after the reload, with the reloaded version', async () => {
      const { detail } = await conflicted()
      fetchMock.mockResolvedValueOnce(json(makeDetail({ status: 'Resolved', version: 5 })))
      await detail.reload()
      fetchMock.mockResolvedValueOnce(json(makeDetail({ status: 'Resolved', priority: 'Low', version: 6 })))

      const result = await detail.save({ priority: 'Low' }, { optimistic: true })

      expect(result.ok).toBe(true)
      expect(recorded(fetchMock.mock.calls.at(-1)!).body).toEqual({ version: 5, priority: 'Low' })
    })

    it('reports a conflict on the edit form save without touching the form alert state', async () => {
      const detail = useTicketDetailStore()
      fetchMock.mockResolvedValueOnce(problem(409, { title: 'Conflict', code: 'TICKET_VERSION_CONFLICT' }))

      const result = await detail.save({ description: 'Mine' }, { optimistic: false })

      expect(result).toMatchObject({ ok: false, error: { isConflict: true } })
      expect(detail.conflict).toBe(true)
      expect(detail.ticket?.description).toBe(makeDetail().description)
    })
  })

  describe('stale reads', () => {
    it('ignores a fetched ticket older than the confirmed one', async () => {
      const detail = useTicketDetailStore()
      fetchMock.mockResolvedValueOnce(json(makeDetail({ status: 'Resolved', version: 2 })))
      await detail.save({ status: 'Resolved' }, { optimistic: true })

      fetchMock.mockResolvedValueOnce(json(makeDetail({ status: 'Open', version: 1 })))
      await detail.reload()

      expect(detail.ticket).toMatchObject({ status: 'Resolved', version: 2 })
      expect(useTicketsStore().items[0]).toMatchObject({ status: 'Resolved', version: 2 })
    })

    it('keeps a conflict in place when the reload brings back an older copy', async () => {
      const detail = useTicketDetailStore()
      fetchMock.mockResolvedValueOnce(json(makeDetail({ priority: 'Low', version: 3 })))
      await detail.save({ priority: 'Low' }, { optimistic: true })
      fetchMock.mockResolvedValueOnce(problem(409, { title: 'Conflict', code: 'TICKET_VERSION_CONFLICT' }))
      await detail.save({ status: 'Closed' }, { optimistic: true })

      fetchMock.mockResolvedValueOnce(json(makeDetail({ version: 2 })))
      await detail.reload()

      expect(detail.conflict).toBe(true)
      expect(detail.ticket?.version).toBe(3)
    })

    it('accepts a copy with the same version, which is how new comments arrive', async () => {
      const detail = useTicketDetailStore()
      const comment = { id: 7, ticketId: 1001, author: 'Ana', body: 'Hi', createdAt: '2026-03-10T10:00:00Z' }
      fetchMock.mockResolvedValueOnce(json(makeDetail({ comments: [comment] })))

      await detail.reload()

      expect(detail.ticket?.comments).toHaveLength(1)
    })

    it('drops a response that belongs to an earlier opening of the same ticket', async () => {
      const detail = useTicketDetailStore()
      const slow = deferred<Response>()
      fetchMock.mockReturnValueOnce(slow.promise)
      const reloading = detail.reload()

      detail.close()
      fetchMock.mockResolvedValueOnce(json(makeDetail({ title: 'Second opening' })))
      await detail.open(1001)
      slow.resolve(json(makeDetail({ title: 'First opening', version: 9 })))
      await reloading

      expect(detail.ticket).toMatchObject({ title: 'Second opening', version: 1 })
    })

    it('ignores a detail response that arrives after another ticket was opened', async () => {
      const detail = useTicketDetailStore()
      detail.close()
      const slow = deferred<Response>()
      fetchMock.mockReturnValueOnce(slow.promise).mockResolvedValueOnce(json(makeDetail({ id: 1002, title: 'Second' })))

      const first = detail.open(1001)
      await detail.open(1002)
      slow.resolve(json(makeDetail({ title: 'First' })))
      await first

      expect(detail.ticket?.title).toBe('Second')
    })
  })

  describe('delete', () => {
    it('deletes with the current version and refetches the list', async () => {
      const detail = useTicketDetailStore()
      fetchMock.mockImplementation((url: string, init?: RequestInit) =>
        Promise.resolve(
          init?.method === 'DELETE'
            ? new Response(null, { status: 204 })
            : url === '/api/tickets/overview'
              ? json({ open: 0 })
              : json(page([makeSummary({ id: 1002, version: 4 })])),
        ),
      )

      await expect(detail.remove()).resolves.toBe(true)

      expect(recorded(fetchMock.mock.calls[0]!)).toMatchObject({ method: 'DELETE', url: '/api/tickets/1001?version=1' })
      expect(useTicketsStore().items.map((row) => row.id)).toEqual([1002])
      await vi.advanceTimersByTimeAsync(250)
      expect(listCalls()).toHaveLength(1)
      expect(overviewCalls()).toHaveLength(1)
    })

    it('waits for a save in flight instead of deleting with a stale version', async () => {
      const detail = useTicketDetailStore()
      fetchMock.mockReturnValueOnce(deferred<Response>().promise)
      void detail.save({ status: 'Resolved' }, { optimistic: true })

      await expect(detail.remove()).resolves.toBe(false)

      expect(fetchMock).toHaveBeenCalledTimes(1)
    })

    it('flags a conflict instead of deleting a ticket that changed', async () => {
      const detail = useTicketDetailStore()
      fetchMock.mockResolvedValueOnce(problem(409, { title: 'Conflict', code: 'TICKET_VERSION_CONFLICT' }))

      await expect(detail.remove()).resolves.toBe(false)

      expect(detail.conflict).toBe(true)
      expect(useTicketsStore().items.map((row) => row.id)).toEqual([1001, 1002])
    })
  })

  it('hands validation errors back to a non-optimistic caller without a toast', async () => {
    const detail = useTicketDetailStore()
    fetchMock.mockResolvedValueOnce(
      problem(400, { code: 'VALIDATION_FAILED', title: 'Invalid', errors: { title: ['Too short.'] } }),
    )

    const result = await detail.save({ title: 'Hi' }, { optimistic: false })

    expect(result).toMatchObject({ ok: false, error: { fieldErrors: { title: ['Too short.'] } } })
    expect(useToastStore().toasts).toEqual([])
  })

  describe('comments', () => {
    const posted = { id: 7, ticketId: 1001, author: 'Support Manager', body: 'Looking into it', createdAt: '2026-03-10T10:00:00Z' }

    it('appends a posted comment, sending only its body, clears the draft and refetches the detail', async () => {
      const detail = useTicketDetailStore()
      detail.commentDraft = 'Looking into it'
      const refetched = makeDetail({
        comments: [posted],
        history: [{ id: 1, ticketId: 1001, at: posted.createdAt, actor: 'Support Manager', kind: 'commented', field: null, from: null, to: null }],
      })
      fetchMock.mockResolvedValueOnce(json(posted)).mockResolvedValueOnce(json(refetched))

      await detail.addComment(detail.commentDraft)
      await vi.advanceTimersByTimeAsync(0)

      expect(recorded(fetchMock.mock.calls[0]!)).toMatchObject({ method: 'POST', url: '/api/tickets/1001/comments', body: { body: 'Looking into it' } })
      expect(recorded(fetchMock.mock.calls[1]!)).toMatchObject({ method: 'GET', url: '/api/tickets/1001' })
      expect(detail.ticket?.comments.map((comment) => comment.id)).toEqual([7])
      expect(detail.ticket?.history).toHaveLength(1)
      expect(detail.ticket?.version).toBe(1)
      expect(detail.commentDraft).toBe('')
    })

    it('announces a posted comment through a toast', async () => {
      const detail = useTicketDetailStore()
      fetchMock.mockResolvedValueOnce(json(posted)).mockResolvedValueOnce(json(makeDetail({ comments: [posted] })))

      await detail.addComment('Looking into it')

      expect(useToastStore().toasts.at(-1)).toMatchObject({ tone: 'success', message: 'Comment posted.' })
    })

    it('takes the same lock as a save and refetches the list for the new comment count', async () => {
      const detail = useTicketDetailStore()
      const response = deferred<Response>()
      fetchMock.mockReturnValueOnce(response.promise)

      const sending = detail.addComment('Looking into it')
      expect(detail.locked).toBe(true)
      expect((await detail.save({ status: 'Closed' }, { optimistic: true })).ok).toBe(false)
      await expect(detail.addComment('Twice')).resolves.toBe(false)

      fetchMock.mockImplementation((url: string) =>
        Promise.resolve(url === '/api/tickets/overview' ? json({ open: 0 }) : json(page([makeSummary({ commentCount: 1 })]))),
      )
      response.resolve(json(posted))
      await sending
      await vi.advanceTimersByTimeAsync(250)

      expect(detail.locked).toBe(false)
      expect(listCalls()).toHaveLength(1)
    })

    it('keeps the draft when posting fails', async () => {
      const detail = useTicketDetailStore()
      detail.commentDraft = 'Looking into it'
      fetchMock.mockResolvedValueOnce(problem(500, { title: 'Server error', code: 'INTERNAL_ERROR' }))

      await expect(detail.addComment(detail.commentDraft)).resolves.toBe(false)

      expect(detail.commentDraft).toBe('Looking into it')
      expect(detail.locked).toBe(false)
    })

    it('does not clear a draft typed in a later opening of the drawer', async () => {
      const detail = useTicketDetailStore()
      const response = deferred<Response>()
      fetchMock.mockReturnValueOnce(response.promise)
      const sending = detail.addComment('Looking into it')

      detail.close()
      fetchMock.mockResolvedValueOnce(json(makeDetail()))
      await detail.open(1001)
      detail.commentDraft = 'A new thought'
      response.resolve(json(posted))
      await sending

      expect(detail.commentDraft).toBe('A new thought')
      expect(detail.ticket?.comments).toEqual([])
    })
  })
})
