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

  it('shows the customer name with the email under it', () => {
    const cell = mountTable().findAll('tbody tr')[0]!.findAll('td')[2]!

    expect(cell.findAll('p').map((line) => line.text())).toEqual(['Maya Chen', 'maya.chen@example.com'])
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

    await wrapper.findAll('tbody input[type="checkbox"]')[0]!.trigger('change')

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
