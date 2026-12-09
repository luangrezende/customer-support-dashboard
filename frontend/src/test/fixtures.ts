import type { ProblemDetails } from '@/types/problem'
import type { PagedResult, TicketDetail, TicketSummary } from '@/types/ticket'

export function makeSummary(overrides: Partial<TicketSummary> = {}): TicketSummary {
  return {
    id: 1001,
    title: 'Cannot log in after password reset',
    customerName: 'Maya Chen',
    customerEmail: 'maya.chen@example.com',
    status: 'Open',
    priority: 'High',
    category: 'Account',
    assignee: null,
    createdAt: '2026-03-10T08:00:00Z',
    updatedAt: '2026-03-10T09:00:00Z',
    resolvedAt: null,
    dueAt: '2026-03-10T16:00:00Z',
    slaState: 'onTrack',
    version: 1,
    commentCount: 0,
    ...overrides,
  }
}

export function makeDetail(overrides: Partial<TicketDetail> = {}): TicketDetail {
  const { commentCount: _commentCount, ...fields } = makeSummary()
  return {
    ...fields,
    description: 'The reset link works but the new password is rejected.',
    comments: [],
    history: [],
    ...overrides,
  }
}

export function page(items: TicketSummary[], overrides: Partial<PagedResult<TicketSummary>> = {}) {
  return { items, total: items.length, page: 1, pageSize: 25, ...overrides }
}

export function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })
}

export function problem(status: number, details: ProblemDetails): Response {
  return new Response(JSON.stringify({ status, ...details }), {
    status,
    headers: { 'Content-Type': 'application/problem+json' },
  })
}

/** A response the test resolves by hand, to observe state while a request is in flight. */
export function deferred<T>() {
  let resolve!: (value: T) => void
  let reject!: (reason: unknown) => void
  const promise = new Promise<T>((res, rej) => {
    resolve = res
    reject = rej
  })
  return { promise, resolve, reject }
}

export interface RecordedRequest {
  method: string
  url: string
  headers: Headers
  body: unknown
}

export function recorded(call: unknown[]): RecordedRequest {
  const [url, init = {}] = call as [string, RequestInit | undefined]
  return {
    method: init.method ?? 'GET',
    url,
    headers: new Headers(init.headers),
    body: typeof init.body === 'string' ? JSON.parse(init.body) : undefined,
  }
}
