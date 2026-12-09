import { describe, expect, it } from 'vitest'
import {
  ATTENTION_VIEW,
  canonicalTicketQuery,
  attentionReason,
  createDefaultQuery,
  resetFilters,
  ticketsLocation,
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

  describe('integers', () => {
    it.each(['-1', '1.5', '1e3', ' 3', '3 ', '+3', '0x10', '', 'NaN', 'Infinity'])('rejects %j', (value) => {
      expect(parseTicketQuery({ page: value, pageSize: value })).toMatchObject({ page: 1, pageSize: 25 })
    })

    it('rejects a number beyond the safe integer range', () => {
      expect(parseTicketQuery({ page: '9007199254740993' }).page).toBe(1)
      expect(parseTicketQuery({ page: '99999999999999999999' }).page).toBe(1)
    })

    it('uses the first value when a parameter is repeated', () => {
      expect(parseTicketQuery({ page: ['4', '9'] }).page).toBe(4)
    })
  })

  describe('page', () => {
    it('clamps to 1..10000', () => {
      expect(parseTicketQuery({ page: '0' }).page).toBe(1)
      expect(parseTicketQuery({ page: '10000' }).page).toBe(10000)
      expect(parseTicketQuery({ page: '10001' }).page).toBe(10000)
      expect(parseTicketQuery({ page: '900719925474099' }).page).toBe(10000)
    })
  })

  describe('pageSize', () => {
    it.each([10, 25, 50, 100])('accepts %i', (size) => {
      expect(parseTicketQuery({ pageSize: String(size) }).pageSize).toBe(size)
    })

    it.each(['0', '1', '9', '30', '101', '500'])('falls back to the default for %s', (size) => {
      expect(parseTicketQuery({ pageSize: size }).pageSize).toBe(25)
    })
  })

  it('accepts calendar days for the date filters and ignores anything else', () => {
    const query = parseTicketQuery({ createdFrom: '2026-12-08', resolvedTo: '2026-13-45', createdTo: 'yesterday' })

    expect(query).toMatchObject({ createdFrom: '2026-12-08', createdTo: null, resolvedFrom: null, resolvedTo: null })
  })

  describe('dates', () => {
    it.each(['2026-02-30', '2026-02-29', '2026-04-31', '2026-00-10', '2026-12-00', '2026-12-32', '2026-1-5', '20261208', '2026-12-08T00:00', ' 2026-12-08'])(
      'drops %j',
      (value) => {
        expect(parseTicketQuery({ createdFrom: value, resolvedTo: value })).toMatchObject({ createdFrom: null, resolvedTo: null })
      },
    )

    it('keeps real days, including a leap day', () => {
      expect(parseTicketQuery({ createdFrom: '2028-02-29', resolvedTo: '2026-12-31' })).toMatchObject({
        createdFrom: '2028-02-29',
        resolvedTo: '2026-12-31',
      })
    })

    it('keeps a range that starts and ends on the same day', () => {
      expect(parseTicketQuery({ createdFrom: '2026-12-08', createdTo: '2026-12-08' })).toMatchObject({
        createdFrom: '2026-12-08',
        createdTo: '2026-12-08',
      })
    })

    it('drops both ends of a range that runs backwards, per pair', () => {
      const query = parseTicketQuery({
        createdFrom: '2026-12-10',
        createdTo: '2026-12-01',
        resolvedFrom: '2026-12-01',
        resolvedTo: '2026-12-10',
      })

      expect(query).toMatchObject({
        createdFrom: null,
        createdTo: null,
        resolvedFrom: '2026-12-01',
        resolvedTo: '2026-12-10',
      })
    })

    it('keeps the valid end of a range when the other one is dropped', () => {
      expect(parseTicketQuery({ createdFrom: '2026-12-10', createdTo: '2026-02-30' })).toMatchObject({
        createdFrom: '2026-12-10',
        createdTo: null,
      })
    })
  })

  it('drops unknown values for every enum and keeps the defaults', () => {
    const query = parseTicketQuery({
      status: 'Pending',
      priority: ['Urgent', 'high'],
      category: 'Sales',
      sla: 'late',
      sort: 'title',
      dir: 'DESC',
    })

    expect(query).toEqual(createDefaultQuery())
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

    expect(serializeTicketQuery(query)).toEqual({ attention: 'true', sort: 'priority' })
    expect(toSearchParams(query).toString()).toBe('attention=true&sort=priority')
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

describe('list links', () => {
  it('resets the filters but keeps the sort and page size', () => {
    const query = parseTicketQuery({ status: 'Open', q: 'login', sort: 'priority', pageSize: '50', page: '3' })

    expect(resetFilters(query)).toEqual({ ...createDefaultQuery(), sort: 'priority', pageSize: 50 })
  })

  it('points at the list route with only the list keys', () => {
    const query = parseTicketQuery({ status: 'Open', edit: '1' })

    expect(ticketsLocation(query)).toEqual({ name: 'tickets', query: { status: ['Open'] } })
  })
})

describe('attentionReason', () => {
  const ticket = { slaState: 'onTrack', priority: 'Medium', assignee: 'Ana', resolvedAt: null } as const

  it('names the first reason a ticket needs attention', () => {
    expect(attentionReason({ ...ticket, slaState: 'breached', priority: 'High', assignee: null })).toBe('Breached')
    expect(attentionReason({ ...ticket, slaState: 'atRisk' })).toBe('At risk')
    expect(attentionReason({ ...ticket, priority: 'High', assignee: null })).toBe('High · unassigned')
  })

  it('returns null for tickets on track, owned or resolved', () => {
    expect(attentionReason(ticket)).toBeNull()
    expect(attentionReason({ ...ticket, slaState: 'met', resolvedAt: '2026-03-10T10:00:00Z' })).toBeNull()
  })
})

describe('canonicalTicketQuery', () => {
  it('leaves a URL that already says what the list shows', () => {
    expect(canonicalTicketQuery({ status: ['Open', 'Resolved'], q: 'refund', page: '2' })).toBeNull()
  })

  it('drops values the list ignored', () => {
    expect(canonicalTicketQuery({ page: 'abc', pageSize: '7', sort: 'bogus', status: ['Nope', 'Open'] })).toEqual({
      status: ['Open'],
    })
  })

  it('keeps the drawer flag and trims the search text', () => {
    expect(canonicalTicketQuery({ q: ' charged ', edit: '1', page: '1' })).toEqual({ q: 'charged', edit: '1' })
  })
})
