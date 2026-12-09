import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createDefaultQuery } from '@/lib/ticketQuery'
import { deferred, json, makeDetail, makeSummary, page, problem, recorded } from '@/test/fixtures'
import { CONFLICT_MESSAGE, useTicketDetailStore } from './ticketDetail'
import { useTicketsStore } from './tickets'
import { useToastStore } from './toasts'

describe('ticket detail store', () => {
  const fetchMock = vi.fn()

  beforeEach(async () => {
    setActivePinia(createPinia())
    fetchMock.mockReset()
    vi.stubGlobal('fetch', fetchMock)

    fetchMock.mockResolvedValueOnce(json(page([makeSummary()])))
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
    expect(detail.saving).toBe(false)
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

  it('rolls back only the failed change when several are in flight', async () => {
    const detail = useTicketDetailStore()
    fetchMock
      .mockResolvedValueOnce(json(makeDetail({ status: 'InProgress', version: 2 })))
      .mockResolvedValueOnce(problem(400, { title: 'Invalid', code: 'VALIDATION_FAILED' }))

    const first = detail.save({ status: 'InProgress' }, { optimistic: true })
    const second = detail.save({ category: 'Billing' }, { optimistic: true })
    expect(detail.ticket).toMatchObject({ status: 'InProgress', category: 'Billing' })
    await Promise.all([first, second])

    expect(recorded(fetchMock.mock.calls[1]!).body).toMatchObject({ version: 2, category: 'Billing' })
    expect(detail.ticket).toMatchObject({ status: 'InProgress', category: 'Account', version: 2 })
  })

  it('reloads the latest version and tells the user on a version conflict', async () => {
    const detail = useTicketDetailStore()
    fetchMock
      .mockResolvedValueOnce(problem(409, { title: 'Conflict', code: 'TICKET_VERSION_CONFLICT' }))
      .mockResolvedValueOnce(json(makeDetail({ status: 'Resolved', assignee: 'Chloe Martin', version: 5 })))

    const result = await detail.save({ status: 'InProgress' }, { optimistic: true })

    expect(result).toMatchObject({ ok: false, error: { code: 'TICKET_VERSION_CONFLICT' } })
    expect(recorded(fetchMock.mock.calls[1]!)).toMatchObject({ method: 'GET', url: '/api/tickets/1001' })
    expect(detail.ticket).toMatchObject({ status: 'Resolved', assignee: 'Chloe Martin', version: 5 })
    expect(useTicketsStore().items[0]).toMatchObject({ status: 'Resolved', version: 5 })
    expect(useToastStore().toasts.at(-1)).toMatchObject({ tone: 'info', message: CONFLICT_MESSAGE })
  })

  it('hands validation errors back to a non-optimistic caller without a toast', async () => {
    const detail = useTicketDetailStore()
    fetchMock.mockResolvedValueOnce(
      problem(400, { code: 'VALIDATION_FAILED', title: 'Invalid', errors: { title: ['Too short.'] } }),
    )

    const result = await detail.save({ title: 'Hi' }, { optimistic: false })

    expect(result).toMatchObject({ ok: false, error: { fieldErrors: { title: ['Too short.'] } } })
    expect(detail.ticket?.title).toBe('Cannot log in after password reset')
    expect(useToastStore().toasts).toEqual([])
  })

  it('appends a posted comment as the current user and clears the draft', async () => {
    const detail = useTicketDetailStore()
    detail.commentDraft = 'Looking into it'
    fetchMock
      .mockResolvedValueOnce(
        json({ id: 7, ticketId: 1001, author: 'Support Manager', body: 'Looking into it', createdAt: '2026-03-10T10:00:00Z' }),
      )
      .mockResolvedValue(json(makeDetail({ version: 2 })))

    await detail.addComment(detail.commentDraft)

    expect(recorded(fetchMock.mock.calls[0]!).body).toEqual({ author: 'Support Manager', body: 'Looking into it' })
    expect(detail.ticket?.comments.map((comment) => comment.id)).toEqual([7])
    expect(detail.commentDraft).toBe('')
  })
})
