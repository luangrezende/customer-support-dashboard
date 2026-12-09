import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createDefaultQuery } from '@/lib/ticketQuery'
import { deferred, json, makeDetail, makeSummary, page, problem, recorded } from '@/test/fixtures'
import { useTicketDetailStore } from './ticketDetail'
import { useTicketsStore } from './tickets'
import { useToastStore } from './toasts'

describe('ticket detail store', () => {
  const fetchMock = vi.fn()

  beforeEach(async () => {
    setActivePinia(createPinia())
    fetchMock.mockReset()
    vi.stubGlobal('fetch', fetchMock)

    fetchMock.mockResolvedValueOnce(json(page([makeSummary(), makeSummary({ id: 1002, version: 4 })])))
    await useTicketsStore().setQuery(createDefaultQuery())
    fetchMock.mockResolvedValueOnce(json(makeDetail()))
    await useTicketDetailStore().open(1001)
    fetchMock.mockClear()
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
  })

  it('sends null, never an empty string, to unassign', async () => {
    const detail = useTicketDetailStore()
    fetchMock.mockResolvedValueOnce(json(makeDetail({ version: 2 })))

    await detail.save({ assignee: null }, { optimistic: true })

    expect(recorded(fetchMock.mock.calls[0]!).body).toEqual({ version: 1, assignee: null })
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

  describe('per-ticket mutation queue', () => {
    it('waits for the previous save and sends the version it returned', async () => {
      const detail = useTicketDetailStore()
      const first = deferred<Response>()
      fetchMock.mockReturnValueOnce(first.promise).mockResolvedValueOnce(json(makeDetail({ priority: 'Low', version: 3 })))

      const saveStatus = detail.save({ status: 'InProgress' }, { optimistic: true })
      const savePriority = detail.save({ priority: 'Low' }, { optimistic: true })
      await Promise.resolve()

      expect(fetchMock).toHaveBeenCalledTimes(1)
      expect(detail.ticket).toMatchObject({ status: 'InProgress', priority: 'Low' })

      first.resolve(json(makeDetail({ status: 'InProgress', version: 2 })))
      await Promise.all([saveStatus, savePriority])

      expect(recorded(fetchMock.mock.calls[1]!).body).toEqual({ version: 2, priority: 'Low' })
      expect(detail.ticket?.version).toBe(3)
    })

    it('rolls back only the failed change', async () => {
      const detail = useTicketDetailStore()
      fetchMock
        .mockResolvedValueOnce(json(makeDetail({ status: 'InProgress', version: 2 })))
        .mockResolvedValueOnce(problem(400, { title: 'Invalid', code: 'VALIDATION_FAILED' }))

      await Promise.all([
        detail.save({ status: 'InProgress' }, { optimistic: true }),
        detail.save({ category: 'Billing' }, { optimistic: true }),
      ])

      expect(detail.ticket).toMatchObject({ status: 'InProgress', category: 'Account', version: 2 })
    })

    it('does not hold up saves for a different ticket', async () => {
      const detail = useTicketDetailStore()
      const slow = deferred<Response>()
      fetchMock.mockReturnValueOnce(slow.promise)
      const pendingSave = detail.save({ status: 'Resolved' }, { optimistic: true })
      await vi.waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(1))

      fetchMock.mockResolvedValueOnce(json(makeDetail({ id: 1002, version: 4 })))
      await detail.open(1002)
      fetchMock.mockResolvedValueOnce(json(makeDetail({ id: 1002, priority: 'Low', version: 5 })))
      await detail.save({ priority: 'Low' }, { optimistic: true })

      expect(recorded(fetchMock.mock.calls[2]!)).toMatchObject({ url: '/api/tickets/1002', body: { version: 4 } })
      slow.resolve(json(makeDetail({ status: 'Resolved', version: 2 })))
      await pendingSave
      expect(useTicketsStore().items[0]).toMatchObject({ status: 'Resolved', version: 2 })
    })
  })

  it('flags a version conflict, rolls back and waits for the user to reload', async () => {
    const detail = useTicketDetailStore()
    fetchMock.mockResolvedValueOnce(
      problem(409, { title: 'Conflict', code: 'TICKET_VERSION_CONFLICT', currentVersion: 5 }),
    )

    const result = await detail.save({ status: 'InProgress' }, { optimistic: true })

    expect(result).toMatchObject({ ok: false, error: { code: 'TICKET_VERSION_CONFLICT' } })
    expect(detail.conflict).toBe(true)
    expect(detail.ticket?.status).toBe('Open')
    expect(fetchMock).toHaveBeenCalledTimes(1)

    fetchMock.mockResolvedValueOnce(json(makeDetail({ status: 'Resolved', version: 5 })))
    await detail.reload()

    expect(detail.conflict).toBe(false)
    expect(detail.ticket).toMatchObject({ status: 'Resolved', version: 5 })
    expect(useTicketsStore().items[0]).toMatchObject({ status: 'Resolved', version: 5 })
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

  it('deletes with the current version', async () => {
    const detail = useTicketDetailStore()
    fetchMock.mockResolvedValueOnce(new Response(null, { status: 204 })).mockResolvedValue(json({ open: 0 }))

    await expect(detail.remove()).resolves.toBe(true)

    expect(recorded(fetchMock.mock.calls[0]!)).toMatchObject({ method: 'DELETE', url: '/api/tickets/1001?version=1' })
    expect(useTicketsStore().items.map((row) => row.id)).toEqual([1002])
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

  it('appends a posted comment as the current user and clears the draft', async () => {
    const detail = useTicketDetailStore()
    detail.commentDraft = 'Looking into it'
    fetchMock
      .mockResolvedValueOnce(
        json({ id: 7, ticketId: 1001, author: 'Support Manager', body: 'Looking into it', createdAt: '2026-03-10T10:00:00Z' }),
      )
      .mockReturnValue(new Promise(() => {}))

    await detail.addComment(detail.commentDraft)

    expect(recorded(fetchMock.mock.calls[0]!).body).toEqual({ author: 'Support Manager', body: 'Looking into it' })
    expect(detail.ticket?.comments.map((comment) => comment.id)).toEqual([7])
    expect(detail.commentDraft).toBe('')
  })
})
