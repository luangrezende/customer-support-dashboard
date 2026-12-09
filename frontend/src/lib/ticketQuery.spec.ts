import { describe, expect, it } from 'vitest'
import {
  ATTENTION_VIEW,
  createDefaultQuery,
  hasActiveFilters,
  nextSort,
  utcDay,
  parseTicketQuery,
  queryKey,
  serializeTicketQuery,
  toSearchParams,
} from './ticketQuery'

describe('parseTicketQuery', () => {
  it('returns the defaults for an empty URL', () => {
    expect(parseTicketQuery({})).toEqual(createDefaultQuery())
  })

  it('reads repeatable and single values', () => {
    const query = parseTicketQuery({
      status: ['Open', 'InProgress'],
      priority: 'High',
      sla: ['breached'],
      assignee: 'Ana Souza',
      q: '  refund ',
      sort: 'dueAt',
      dir: 'asc',
      page: '3',
      pageSize: '50',
    })

    expect(query).toMatchObject({
      status: ['Open', 'InProgress'],
      priority: ['High'],
      sla: ['breached'],
      assignee: 'Ana Souza',
      q: 'refund',
      sort: 'dueAt',
      dir: 'asc',
      page: 3,
      pageSize: 50,
    })
  })

  it('drops unknown enum values and keeps a canonical order', () => {
    const query = parseTicketQuery({ status: ['Closed', 'Pending', 'Open', 'Open'], category: 'Billing' })

    expect(query.status).toEqual(['Open', 'Closed'])
    expect(query.category).toEqual(['Billing'])
  })

  it('falls back to defaults for malformed paging and sorting', () => {
    const query = parseTicketQuery({ page: '0', pageSize: 'abc', sort: 'title', dir: 'sideways' })

    expect(query).toMatchObject({ page: 1, pageSize: 25, sort: 'createdAt', dir: 'desc' })
  })

  it('caps the page size at the API maximum', () => {
    expect(parseTicketQuery({ pageSize: '500' }).pageSize).toBe(100)
  })

  it('accepts calendar days for the date filters and ignores anything else', () => {
    const query = parseTicketQuery({ createdFrom: '2026-12-08', resolvedTo: '2026-13-45', createdTo: 'yesterday' })

    expect(query).toMatchObject({ createdFrom: '2026-12-08', createdTo: null, resolvedFrom: null, resolvedTo: null })
  })

  it('reads the attention quick view only from an explicit true', () => {
    expect(parseTicketQuery({ attention: 'true' }).attention).toBe(true)
    expect(parseTicketQuery({ attention: '1' }).attention).toBe(false)
  })

  it('treats a blank assignee as anyone', () => {
    expect(parseTicketQuery({ assignee: '  ' }).assignee).toBeNull()
  })
})

describe('serializeTicketQuery', () => {
  it('omits defaults so the plain list has a clean URL', () => {
    expect(serializeTicketQuery(createDefaultQuery())).toEqual({})
  })

  it('round-trips through the URL representation', () => {
    const query = {
      ...createDefaultQuery(),
      status: ['Resolved' as const],
      assignee: 'unassigned',
      q: 'login',
      createdFrom: '2026-12-01',
      sort: 'priority' as const,
      page: 2,
    }

    expect(parseTicketQuery(serializeTicketQuery(query) as Record<string, string | string[]>)).toEqual(query)
  })
})

describe('toSearchParams', () => {
  it('repeats multi-value parameters for the API', () => {
    const params = toSearchParams({ ...createDefaultQuery(), status: ['Open', 'InProgress'], q: 'vpn down' })

    expect(params.getAll('status')).toEqual(['Open', 'InProgress'])
    expect(params.toString()).toBe('status=Open&status=InProgress&q=vpn+down')
  })
})

describe('queryKey and hasActiveFilters', () => {
  it('gives equal keys to equivalent URLs', () => {
    const a = parseTicketQuery({ status: ['Open', 'Closed'] })
    const b = parseTicketQuery({ status: ['Closed', 'Open'], page: '1' })

    expect(queryKey(a)).toBe(queryKey(b))
  })

  it('writes the attention quick view for the URL and the API', () => {
    const query = { ...createDefaultQuery(), ...ATTENTION_VIEW }

    expect(serializeTicketQuery(query)).toEqual({ attention: 'true', sort: 'dueAt', dir: 'asc' })
    expect(toSearchParams(query).toString()).toBe('attention=true&sort=dueAt&dir=asc')
    expect(hasActiveFilters(query)).toBe(false)
  })

  it('counts a date range as an active filter', () => {
    expect(hasActiveFilters({ ...createDefaultQuery(), resolvedFrom: '2026-12-08' })).toBe(true)
  })

  it('ignores sorting and paging when deciding whether filters are active', () => {
    expect(hasActiveFilters({ ...createDefaultQuery(), sort: 'dueAt', page: 4 })).toBe(false)
    expect(hasActiveFilters({ ...createDefaultQuery(), assignee: 'unassigned' })).toBe(true)
  })
})

describe('utcDay', () => {
  it('uses the UTC calendar day', () => {
    expect(utcDay(Date.parse('2026-12-08T23:30:00-03:00'))).toBe('2026-12-09')
  })
})

describe('nextSort', () => {
  it('starts a new column in its natural direction', () => {
    expect(nextSort(createDefaultQuery(), 'dueAt')).toEqual({ sort: 'dueAt', dir: 'asc' })
    expect(nextSort(createDefaultQuery(), 'priority')).toEqual({ sort: 'priority', dir: 'desc' })
  })

  it('flips the direction of the current column', () => {
    expect(nextSort({ ...createDefaultQuery(), sort: 'dueAt', dir: 'asc' }, 'dueAt')).toEqual({
      sort: 'dueAt',
      dir: 'desc',
    })
  })
})
