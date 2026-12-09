import { afterEach, describe, expect, it, vi } from 'vitest'
import { json, problem, recorded } from '@/test/fixtures'
import { ApiError, loadFailureHint, request, setActorResolver, userMessage } from './http'

describe('request', () => {
  afterEach(() => setActorResolver(() => 'Support Manager'))

  it('sends JSON with the current actor and returns the parsed body', async () => {
    const fetchMock = vi.fn().mockResolvedValue(json({ ok: true }))
    vi.stubGlobal('fetch', fetchMock)
    setActorResolver(() => 'Ana Souza')

    const result = await request<{ ok: boolean }>('/tickets', { method: 'POST', body: { title: 'Hi' } })

    const sent = recorded(fetchMock.mock.calls[0]!)
    expect(result).toEqual({ ok: true })
    expect(sent).toMatchObject({ method: 'POST', url: '/api/tickets', body: { title: 'Hi' } })
    expect(sent.headers.get('X-Actor')).toBe('Ana Souza')
    expect(sent.headers.get('Content-Type')).toBe('application/json')
  })

  it('returns undefined for 204 No Content', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(null, { status: 204 })))

    await expect(request<void>('/tickets/1', { method: 'DELETE' })).resolves.toBeUndefined()
  })

  it('turns ProblemDetails into a typed ApiError', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(
        problem(400, {
          title: 'Validation failed',
          detail: 'One or more fields are invalid.',
          code: 'VALIDATION_FAILED',
          errors: { title: ['Title must be at least 3 characters.'] },
        }),
      ),
    )

    const error = await request('/tickets', { method: 'POST', body: {} }).catch((caught: unknown) => caught)

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({
      status: 400,
      code: 'VALIDATION_FAILED',
      message: 'One or more fields are invalid.',
      fieldErrors: { title: ['Title must be at least 3 characters.'] },
    })
  })

  it('derives a code from the status when the body is not a problem document', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response('Bad gateway', { status: 502 })))

    await expect(request('/team')).rejects.toMatchObject({ status: 502, code: 'INTERNAL_ERROR' })
  })

  it('reports network failures as NETWORK_ERROR', async () => {
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('Failed to fetch')))

    await expect(request('/team')).rejects.toMatchObject({ status: 0, code: 'NETWORK_ERROR' })
  })

  it('keeps the conflicting ids of a rejected bulk update', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(problem(409, { code: 'TICKET_VERSION_CONFLICT', title: 'Conflict', conflicts: [1002, 1007] })),
    )

    await expect(request('/tickets/bulk', { method: 'POST', body: {} })).rejects.toMatchObject({
      isConflict: true,
      conflictIds: [1002, 1007],
    })
  })
})

describe('userMessage', () => {
  it('hides server internals behind a reference id', () => {
    const error = new ApiError(500, 'INTERNAL_ERROR', 'NullReferenceException at ...', { traceId: '00-abc' })

    expect(userMessage(error)).toBe('Something went wrong on our side. Reference: 00-abc.')
  })
})

describe('loadFailureHint', () => {
  it('points at the API when it cannot be reached', () => {
    expect(loadFailureHint(new ApiError(0, 'NETWORK_ERROR', 'Failed to fetch'))).toBe(
      'Check that the API is running, then retry.',
    )
  })

  it('never echoes the raw server message', () => {
    const hint = loadFailureHint(new ApiError(500, 'INTERNAL_ERROR', 'Internal error', { traceId: 't-9' }))

    expect(hint).toBe('The server could not answer. Reference: t-9. Retry in a moment.')
  })
})
