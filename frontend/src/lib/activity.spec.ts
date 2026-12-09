import { describe, expect, it } from 'vitest'
import type { TicketEvent } from '@/types/ticket'
import { buildActivity, describeEvent, isCustomerAuthor } from './activity'

const event = (overrides: Partial<TicketEvent>): TicketEvent => ({
  id: 1,
  ticketId: 1001,
  at: '2026-03-10T08:00:00Z',
  actor: 'Ana Souza',
  kind: 'updated',
  field: null,
  from: null,
  to: null,
  ...overrides,
})

describe('buildActivity', () => {
  it('merges history (newest first) and comments into one oldest-first feed', () => {
    const history = [
      event({ id: 3, kind: 'commented', at: '2026-03-10T10:00:00Z' }),
      event({ id: 2, field: 'status', from: 'Open', to: 'InProgress', at: '2026-03-10T09:00:00Z' }),
      event({ id: 1, kind: 'created', at: '2026-03-10T08:00:00Z' }),
    ]
    const comments = [{ id: 9, ticketId: 1001, author: 'Ana Souza', body: 'On it', createdAt: '2026-03-10T10:00:00Z' }]

    expect(buildActivity(comments, history).map((item) => item.key)).toEqual(['e1', 'e2', 'c9'])
  })
})

describe('describeEvent', () => {
  it.each([
    [event({ kind: 'created' }), 'created the ticket'],
    [event({ field: 'status', from: 'Open', to: 'InProgress' }), 'changed status from “Open” to “In progress”'],
    [event({ field: 'category', from: 'General', to: 'FeatureRequest' }), 'changed category from “General” to “Feature request”'],
    [event({ field: 'assignee', from: null, to: 'Ben Carter' }), 'assigned to Ben Carter'],
    [event({ field: 'assignee', from: 'Ben Carter', to: null }), 'unassigned Ben Carter'],
    [event({ field: 'customerEmail', from: null, to: 'a@example.com' }), 'changed customer email from empty to “a@example.com”'],
    [event({ field: 'description', from: 'a', to: 'b' }), 'edited the description'],
    [event({ kind: 'deleted-comment' }), 'deleted a comment'],
  ])('describes %#', (input, expected) => {
    expect(describeEvent(input)).toBe(expected)
  })
})

describe('isCustomerAuthor', () => {
  const customer = { customerName: 'Oliver Grant', customerEmail: 'oliver.grant@example.com' }

  it('matches the customer by name or email, ignoring case and spaces', () => {
    expect(isCustomerAuthor(' oliver grant ', customer)).toBe(true)
    expect(isCustomerAuthor('Oliver.Grant@example.com', customer)).toBe(true)
  })

  it('treats anyone else, or a ticket without contact details, as an agent', () => {
    expect(isCustomerAuthor('Chloe Martin', customer)).toBe(false)
    expect(isCustomerAuthor('', { customerName: null, customerEmail: null })).toBe(false)
    expect(isCustomerAuthor('Oliver Grant', { customerName: null, customerEmail: null })).toBe(false)
  })
})
