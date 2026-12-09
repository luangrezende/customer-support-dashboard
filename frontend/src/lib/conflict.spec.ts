import { describe, expect, it } from 'vitest'
import { makeDetail } from '@/test/fixtures'
import type { TicketEvent } from '@/types/ticket'
import { describeChange, describeTeammateChanges, remainingChanges } from './conflict'

function event(id: number, actor: string, at: string, overrides: Partial<TicketEvent> = {}): TicketEvent {
  return { id, ticketId: 1001, at, actor, kind: 'updated', field: 'status', from: 'Open', to: 'Resolved', ...overrides }
}

describe('describeTeammateChanges', () => {
  it('names the actor and the fields that changed, with short values', () => {
    const before = makeDetail()
    const after = makeDetail({
      status: 'Resolved',
      title: 'Renamed',
      version: 3,
      history: [event(1, 'Ana Souza', '2026-03-10T10:00:00Z')],
    })

    expect(describeTeammateChanges(before, after)).toBe('Ana Souza changed Status to Resolved and Title.')
  })

  it('lists three or more changes and several actors', () => {
    const before = makeDetail({ assignee: null })
    const after = makeDetail({
      priority: 'Low',
      assignee: 'Ben Okafor',
      category: 'Billing',
      history: [event(1, 'Ana Souza', '2026-03-10T10:00:00Z'), event(2, 'Ben Okafor', '2026-03-10T11:00:00Z')],
    })

    expect(describeTeammateChanges(before, after)).toBe(
      'Ben Okafor and Ana Souza changed Priority to Low, Assignee to Ben Okafor and Category to Billing.',
    )
  })

  it('ignores history entries the user already had', () => {
    const seen = event(1, 'Ana Souza', '2026-03-10T09:00:00Z')
    const before = makeDetail({ history: [seen] })
    const after = makeDetail({ priority: 'Low', history: [seen, event(2, 'Ben Okafor', '2026-03-10T10:00:00Z')] })

    expect(describeTeammateChanges(before, after)).toBe('Ben Okafor changed Priority to Low.')
  })

  it('falls back to "A teammate" without a history entry and is null when nothing differs', () => {
    expect(describeTeammateChanges(makeDetail(), makeDetail({ status: 'Closed' }))).toBe('A teammate changed Status to Closed.')
    expect(describeTeammateChanges(makeDetail(), makeDetail({ version: 9 }))).toBeNull()
  })
})

describe('remainingChanges', () => {
  it('keeps only what the reloaded ticket does not already have', () => {
    const fresh = makeDetail({ priority: 'Low', assignee: 'Ana Souza' })

    expect(remainingChanges({ priority: 'Low', status: 'Closed' }, fresh)).toEqual({ status: 'Closed' })
    expect(remainingChanges({ priority: 'Low' }, fresh)).toBeNull()
    expect(remainingChanges({ assignee: 'Ana Souza' }, fresh)).toBeNull()
    expect(remainingChanges({ assignee: null }, fresh)).toEqual({ assignee: null })
  })
})

describe('describeChange', () => {
  it('phrases a change as an action', () => {
    expect(describeChange({ priority: 'Low' })).toBe('Set Priority to Low')
    expect(describeChange({ status: 'InProgress' })).toBe('Set Status to In progress')
    expect(describeChange({ assignee: null })).toBe('Set Assignee to Unassigned')
    expect(describeChange({ assignee: 'Ana Souza' })).toBe('Set Assignee to Ana Souza')
  })
})
