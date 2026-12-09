import type { LocationQuery, LocationQueryRaw } from 'vue-router'
import type { SortDirection, SortField, TicketQuery } from '@/types/query'
import type { SlaState, TicketCategory, TicketPriority, TicketStatus, TicketSummary } from '@/types/ticket'

export const TICKET_STATUSES: readonly TicketStatus[] = ['Open', 'InProgress', 'Resolved', 'Closed']
export const TICKET_PRIORITIES: readonly TicketPriority[] = ['High', 'Medium', 'Low']
export const TICKET_CATEGORIES: readonly TicketCategory[] = [
  'General',
  'Billing',
  'Technical',
  'Account',
  'FeatureRequest',
]
export const SLA_STATES: readonly SlaState[] = ['breached', 'atRisk', 'onTrack', 'met']
export const SORT_FIELDS: readonly SortField[] = ['createdAt', 'updatedAt', 'priority', 'status', 'dueAt']
export const PAGE_SIZES: readonly number[] = [10, 25, 50, 100]
export const UNASSIGNED = 'unassigned'

const MAX_PAGE = 10_000
export const DATE_KEYS = ['createdFrom', 'createdTo', 'resolvedFrom', 'resolvedTo'] as const
const DAY = /^\d{4}-\d{2}-\d{2}$/

/** The API counts "today" from 00:00 UTC, so day filters use the UTC calendar too. */
export function utcDay(at: number): string {
  return new Date(at).toISOString().slice(0, 10)
}

const DEFAULT_QUERY: Readonly<TicketQuery> = Object.freeze({
  status: [],
  priority: [],
  category: [],
  assignee: null,
  sla: [],
  q: '',
  attention: false,
  createdFrom: null,
  createdTo: null,
  resolvedFrom: null,
  resolvedTo: null,
  sort: 'createdAt',
  dir: 'desc',
  page: 1,
  pageSize: 25,
})

/**
 * The "Needs attention" quick view, highest priority first. The API breaks ties by the nearest SLA
 * due date and then by id, so within a priority the most urgent deadline still leads.
 */
export const ATTENTION_VIEW: Readonly<Pick<TicketQuery, 'attention' | 'sort' | 'dir'>> = Object.freeze({
  attention: true,
  sort: 'priority',
  dir: 'desc',
})

export function createDefaultQuery(): TicketQuery {
  return { ...DEFAULT_QUERY, status: [], priority: [], category: [], sla: [] }
}

/** Unresolved work: the base of most overview links. */
export const ACTIVE_STATUSES: Readonly<Pick<TicketQuery, 'status'>> = Object.freeze({ status: ['Open', 'InProgress'] })

/** No filters, but the user's sort and page size: the base for links that replace the current filters. */
export function resetFilters(query: TicketQuery): TicketQuery {
  const { sort, dir, pageSize } = query
  return { ...createDefaultQuery(), sort, dir, pageSize }
}

/** The list route for a query; only the list's own keys are written. */
export function ticketsLocation(query: TicketQuery) {
  return { name: 'tickets', query: serializeTicketQuery(query) } as const
}

export type AttentionReason = 'Breached' | 'At risk' | 'High · unassigned'

/** Why a ticket is in the Needs attention view, mirroring the API's rule; null when it is not. */
export function attentionReason(ticket: Pick<TicketSummary, 'slaState' | 'priority' | 'assignee' | 'resolvedAt'>): AttentionReason | null {
  if (ticket.resolvedAt !== null) return null
  if (ticket.slaState === 'breached') return 'Breached'
  if (ticket.slaState === 'atRisk') return 'At risk'
  if (ticket.priority === 'High' && !ticket.assignee) return 'High · unassigned'
  return null
}

/**
 * Reads the list state from the URL. Anything unknown or malformed falls back to the default,
 * so a hand-edited or stale link still renders a sensible list instead of an API error.
 */
export function parseTicketQuery(raw: LocationQuery): TicketQuery {
  const pageSize = toInt(first(raw.pageSize))
  const page = toInt(first(raw.page))
  const assignee = first(raw.assignee)?.trim()
  const created = toDayRange(first(raw.createdFrom), first(raw.createdTo))
  const resolved = toDayRange(first(raw.resolvedFrom), first(raw.resolvedTo))

  return {
    status: pickAll(raw.status, TICKET_STATUSES),
    priority: pickAll(raw.priority, TICKET_PRIORITIES),
    category: pickAll(raw.category, TICKET_CATEGORIES),
    sla: pickAll(raw.sla, SLA_STATES),
    assignee: assignee ? assignee : null,
    q: first(raw.q)?.trim() ?? '',
    attention: first(raw.attention) === 'true',
    createdFrom: created.from,
    createdTo: created.to,
    resolvedFrom: resolved.from,
    resolvedTo: resolved.to,
    sort: pickOne(first(raw.sort), SORT_FIELDS) ?? DEFAULT_QUERY.sort,
    dir: pickOne<SortDirection>(first(raw.dir), ['asc', 'desc']) ?? DEFAULT_QUERY.dir,
    page: page === null ? DEFAULT_QUERY.page : Math.min(Math.max(page, 1), MAX_PAGE),
    pageSize: pageSize !== null && PAGE_SIZES.includes(pageSize) ? pageSize : DEFAULT_QUERY.pageSize,
  }
}

/** Writes only what differs from the defaults, so a plain list keeps a clean URL. */
export function serializeTicketQuery(query: TicketQuery): LocationQueryRaw {
  const out: LocationQueryRaw = {}
  if (query.status.length) out.status = [...query.status]
  if (query.priority.length) out.priority = [...query.priority]
  if (query.category.length) out.category = [...query.category]
  if (query.sla.length) out.sla = [...query.sla]
  if (query.assignee) out.assignee = query.assignee
  if (query.q) out.q = query.q
  if (query.attention) out.attention = 'true'
  for (const key of DATE_KEYS) {
    const day = query[key]
    if (day) out[key] = day
  }
  if (query.sort !== DEFAULT_QUERY.sort) out.sort = query.sort
  if (query.dir !== DEFAULT_QUERY.dir) out.dir = query.dir
  if (query.page !== DEFAULT_QUERY.page) out.page = String(query.page)
  if (query.pageSize !== DEFAULT_QUERY.pageSize) out.pageSize = String(query.pageSize)
  return out
}

/** Keys the drawer reads on top of the list state. */
const DRAWER_KEYS = ['edit'] as const

/**
 * What the URL should say for a query string: the list state as `parseTicketQuery` understood it,
 * written back by `serializeTicketQuery`, plus the drawer's own keys. Null when the URL already
 * says that, so a hand-edited link such as `?page=abc&status=Nope` is cleaned up once.
 */
export function canonicalTicketQuery(raw: LocationQuery): LocationQueryRaw | null {
  const canonical = serializeTicketQuery(parseTicketQuery(raw))
  for (const key of DRAWER_KEYS) {
    if (raw[key] != null) canonical[key] = raw[key]
  }
  return flatQuery(raw) === flatQuery(canonical) ? null : canonical
}

function flatQuery(query: LocationQuery | LocationQueryRaw): string {
  return Object.keys(query)
    .filter((key) => query[key] !== undefined)
    .sort()
    .map((key) => `${key}=${[query[key]].flat().map(String).join(',')}`)
    .join('&')
}

export function toSearchParams(query: TicketQuery): URLSearchParams {
  const params = new URLSearchParams()
  for (const [key, value] of Object.entries(serializeTicketQuery(query))) {
    for (const item of Array.isArray(value) ? value : [value]) {
      if (item != null) params.append(key, String(item))
    }
  }
  return params
}

/** Stable identity for a query, used to skip refetching when nothing relevant changed. */
export function queryKey(query: TicketQuery): string {
  return toSearchParams(query).toString()
}

/** The attention quick view is not a filter: it never counts as one and clearing filters keeps it. */
export function hasActiveFilters(query: TicketQuery): boolean {
  return (
    query.status.length > 0 ||
    query.priority.length > 0 ||
    query.category.length > 0 ||
    query.sla.length > 0 ||
    query.assignee !== null ||
    query.q !== '' ||
    DATE_KEYS.some((key) => query[key] !== null)
  )
}

function first(value: LocationQuery[string] | undefined): string | undefined {
  const item = Array.isArray(value) ? value[0] : value
  return item ?? undefined
}

function pickAll<T extends string>(value: LocationQuery[string] | undefined, allowed: readonly T[]): T[] {
  const values = Array.isArray(value) ? value : [value]
  const picked = new Set<T>()
  for (const item of values) {
    const match = pickOne(item ?? undefined, allowed)
    if (match) picked.add(match)
  }
  return allowed.filter((item) => picked.has(item))
}

function pickOne<T extends string>(value: string | undefined, allowed: readonly T[]): T | undefined {
  return allowed.find((item) => item === value)
}

/** Only a real calendar day survives: 2026-02-30 would otherwise be read as a March date. */
function toDay(value: string | undefined): string | null {
  if (!value || !DAY.test(value)) return null
  const at = Date.parse(`${value}T00:00:00Z`)
  return Number.isNaN(at) || utcDay(at) !== value ? null : value
}

/** A range that ends before it starts cannot be what the link meant, so neither end is kept. */
function toDayRange(from: string | undefined, to: string | undefined): { from: string | null; to: string | null } {
  const range = { from: toDay(from), to: toDay(to) }
  return range.from && range.to && range.from > range.to ? { from: null, to: null } : range
}

function toInt(value: string | undefined): number | null {
  if (value === undefined || !/^\d+$/.test(value)) return null
  const number = Number(value)
  return Number.isSafeInteger(number) ? number : null
}

/** The direction a column starts in: most urgent or most recent first. */
const NATURAL_DIRECTION: Record<SortField, SortDirection> = {
  createdAt: 'desc',
  updatedAt: 'desc',
  priority: 'desc',
  status: 'asc',
  dueAt: 'asc',
}

export function nextSort(query: TicketQuery, field: SortField): Pick<TicketQuery, 'sort' | 'dir'> {
  if (query.sort !== field) return { sort: field, dir: NATURAL_DIRECTION[field] }
  return { sort: field, dir: query.dir === 'asc' ? 'desc' : 'asc' }
}
