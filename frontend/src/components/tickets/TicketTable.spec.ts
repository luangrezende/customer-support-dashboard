import { mount } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { makeSummary } from '@/test/fixtures'
import TicketTable from './TicketTable.vue'

const NOW = Date.parse('2026-03-10T12:00:00Z')

function mountTable(overrides: Partial<InstanceType<typeof TicketTable>['$props']> = {}) {
  return mount(TicketTable, {
    props: {
      tickets: [
        makeSummary({ id: 1001, status: 'InProgress', priority: 'High', assignee: 'Ana Souza' }),
        makeSummary({ id: 1002, title: 'Refund not received', status: 'Resolved', priority: 'Low' }),
      ],
      selectedIds: new Set<number>(),
      openId: null,
      sort: 'createdAt',
      dir: 'desc',
      now: NOW,
      ...overrides,
    },
  })
}

describe('TicketTable', () => {
  it('gives the title button a 44 px target on coarse pointers', () => {
    const title = mountTable().get('[data-ticket-title="1001"]')

    expect(title.classes()).toContain('pointer-coarse:min-h-11')
  })

  it('renders status and priority as text, not colour alone', () => {
    const rows = mountTable().findAll('tbody tr')

    expect(rows[0]!.text()).toContain('#1001')
    expect(rows[0]!.text()).toContain('In progress')
    expect(rows[0]!.text()).toContain('High')
    expect(rows[0]!.text()).toContain('Ana Souza')
    expect(rows[1]!.text()).toContain('Resolved')
    expect(rows[1]!.text()).toContain('Low')
    expect(rows[1]!.text()).toContain('Unassigned')
  })

  it('puts number, customer, update time and comments on one meta line under the title', () => {
    const cell = mountTable({
      tickets: [makeSummary({ id: 1063, commentCount: 2, updatedAt: '2026-03-10T09:00:00Z' })],
    }).findAll('tbody tr')[0]!.findAll('td')[2]!

    expect(cell.find('p').text().replace(/\s+/g, ' ')).toBe('#1063 · Maya Chen · updated 3h ago · 2 comments')
  })

  it('falls back to the email when the customer has no name', () => {
    const cell = mountTable({ tickets: [makeSummary({ customerName: null })] }).findAll('tbody tr')[0]!.findAll('td')[2]!

    expect(cell.find('p').text()).toContain('maya.chen@example.com')
  })

  it('says why each row needs attention only in the attention view', () => {
    const tickets = [
      makeSummary({ id: 1, slaState: 'breached' }),
      makeSummary({ id: 2, slaState: 'atRisk', assignee: 'Ana Souza' }),
      makeSummary({ id: 3, priority: 'High', assignee: null }),
    ]

    const reasons = mountTable({ tickets, attention: true })
      .findAll('tbody tr')
      .map((row) => row.findAll('td')[2]!.findAll('span').at(-1)!.text())
    expect(reasons).toEqual(['Breached', 'At risk', 'High · unassigned'])
    expect(mountTable({ tickets }).text()).not.toContain('Breached')
  })

  it('opens the row menu without opening the ticket', async () => {
    const wrapper = mountTable()

    await wrapper.find('button[aria-label="Actions for ticket #1001"]').trigger('click')
    await wrapper.findAll('[role="menuitem"]').find((item) => item.text() === 'Edit')!.trigger('click')

    expect(wrapper.emitted('open')).toBeUndefined()
    expect(wrapper.emitted('action')?.[0]?.[1]).toBe('edit')
  })

  it('marks Created as the sorted column by default', () => {
    const header = mountTable().findAll('th').find((th) => th.text().includes('Created'))!

    expect(header.attributes('aria-sort')).toBe('descending')
  })

  it('emits open with the ticket id when a row is clicked', async () => {
    const wrapper = mountTable()

    await wrapper.findAll('tbody tr')[1]!.trigger('click')

    expect(wrapper.emitted('open')).toEqual([[1002]])
  })

  it('toggles selection without opening the ticket', async () => {
    const wrapper = mountTable()

    await wrapper.findAll('tbody input[type="checkbox"]')[0]!.setValue(true)

    expect(wrapper.emitted('toggle')).toEqual([[1001]])
    expect(wrapper.emitted('open')).toBeUndefined()
  })

  it('reflects the current sort on its column header', async () => {
    const wrapper = mountTable({ sort: 'dueAt', dir: 'asc' })

    const header = wrapper.findAll('th').find((th) => th.text().includes('SLA due'))!
    expect(header.attributes('aria-sort')).toBe('ascending')

    await header.find('button').trigger('click')
    expect(wrapper.emitted('sort')).toEqual([['dueAt']])
  })
})
