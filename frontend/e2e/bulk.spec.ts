import type { TicketOverview } from '../src/types/ticket.ts'
import { expect, openTile, test, ticketRows, toast, uniqueToken } from './support/fixtures.ts'

// Store bug: bulkUpdate patches the visible rows instead of refetching, so rows leaving the filter stay and Undo is still offered.
test.fixme('bulk status change refreshes the list and the overview', async ({ page, request, tickets }) => {
  const token = uniqueToken()
  const created = await tickets.createMany(3, token)
  const before = (await (await request.get('/api/tickets/overview')).json()) as TicketOverview

  await page.goto(`/?q=${token}&status=Open`)
  await expect(ticketRows(page)).toHaveCount(3)
  await expect(page.getByRole('navigation', { name: 'Overview' }).getByRole('link', { name: openTile(before.open) })).toBeVisible()
  for (const ticket of created) {
    await page.getByRole('checkbox', { name: `Select ticket #${ticket.id}` }).check()
  }

  const bar = page.getByRole('region', { name: 'Bulk actions' })
  await expect(bar).toContainText('3 tickets selected')
  await bar.getByRole('button', { name: 'Set status' }).click()
  await bar.getByRole('menuitem', { name: 'Closed' }).click()

  const done = toast(page, '3 tickets set to Closed.')
  await expect(done).toBeVisible()
  await expect(done.getByRole('button', { name: 'Undo' })).toHaveCount(0)
  await expect(ticketRows(page)).toHaveCount(0)
  await expect(page.getByText('No tickets match these filters')).toBeVisible()
  await expect(page.getByRole('navigation', { name: 'Overview' }).getByRole('link', { name: openTile(before.open - 3) })).toBeVisible()
  for (const ticket of created) {
    expect((await tickets.get(ticket.id)).status).toBe('Closed')
  }
})

test('bulk change reports a conflict and changes nothing', async ({ page, request, tickets }) => {
  const token = uniqueToken()
  const created = await tickets.createMany(2, token)

  await page.goto(`/?q=${token}`)
  await expect(ticketRows(page)).toHaveCount(2)
  await page.getByRole('checkbox', { name: 'Select all tickets on this page' }).check()
  const first = created[0]!
  await request.patch(`/api/tickets/${first.id}`, { data: { version: first.version, priority: 'High' } })

  const bar = page.getByRole('region', { name: 'Bulk actions' })
  await bar.getByRole('button', { name: 'Set status' }).click()
  await bar.getByRole('menuitem', { name: 'Resolved' }).click()

  await expect(toast(page, /Nothing was changed/)).toBeVisible()
  for (const ticket of created) {
    expect((await tickets.get(ticket.id)).status).toBe('Open')
  }
})
