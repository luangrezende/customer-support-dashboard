import type { TicketOverview } from '../src/types/ticket.ts'
import { expect, openTile, test, ticketRows, toast, uniqueToken } from './support/fixtures.ts'

test('bulk status change refreshes the list and the overview', async ({ page, request, tickets }) => {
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
  await expect(done.getByRole('button', { name: 'Undo' })).toBeVisible()
  await expect(ticketRows(page)).toHaveCount(0)
  await expect(page.getByText('No tickets match these filters')).toBeVisible()
  await expect(page.getByRole('navigation', { name: 'Overview' }).getByRole('link', { name: openTile(before.open - 3) })).toBeVisible()
  for (const ticket of created) {
    expect((await tickets.get(ticket.id)).status).toBe('Closed')
  }
})

test('undo puts each ticket back to the value it had', async ({ page, tickets }) => {
  const token = uniqueToken()
  const low = await tickets.create({ token, title: `E2E undo low ${token}`, priority: 'Low' })
  const high = await tickets.create({ token, title: `E2E undo high ${token}`, priority: 'High' })

  await page.goto(`/?q=${token}`)
  await expect(ticketRows(page)).toHaveCount(2)
  await page.getByRole('checkbox', { name: 'Select all tickets on this page' }).check()
  const bar = page.getByRole('region', { name: 'Bulk actions' })
  await bar.getByRole('button', { name: 'Set priority' }).click()
  await bar.getByRole('menuitem', { name: 'Medium' }).click()

  const done = toast(page, '2 tickets set to Medium priority.')
  await expect(done).toBeVisible()
  expect((await tickets.get(low.id)).priority).toBe('Medium')
  await done.getByRole('button', { name: 'Undo' }).click()

  await expect(toast(page, /Undone: 2 tickets back to the previous priority/)).toBeVisible()
  await expect.poll(async () => (await tickets.get(low.id)).priority).toBe('Low')
  await expect.poll(async () => (await tickets.get(high.id)).priority).toBe('High')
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
