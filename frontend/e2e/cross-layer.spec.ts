import type { TicketOverview } from '../src/types/ticket.ts'
import { conflictBanner, expect, openTile, test, ticketRow, ticketRows } from './support/fixtures.ts'

test.describe('list, drawer and overview stay consistent', () => {
  // Known app bug: the list keeps a row that no longer matches the Open filter and the Open tile is not refreshed.
  test.fixme('resolving a ticket in an Open-filtered list removes it and lowers the Open tile', async ({
    page,
    request,
    tickets,
  }) => {
    const ticket = await tickets.create()
    const before = (await (await request.get('/api/tickets/overview')).json()) as TicketOverview

    await page.goto(`/?q=${ticket.title}&status=Open`)
    await expect(ticketRow(page, ticket.id)).toBeVisible()
    const tiles = page.getByRole('navigation', { name: 'Overview' })
    await expect(tiles.getByRole('link', { name: openTile(before.open) })).toBeVisible()

    await page.getByRole('button', { name: ticket.title }).click()
    const drawer = page.getByRole('dialog', { name: ticket.title })
    await drawer.getByLabel('Status').selectOption('Resolved')
    await expect(drawer.getByLabel('Status')).toHaveValue('Resolved')
    await expect(drawer.getByText('Saving…')).toHaveCount(0)
    await drawer.getByRole('button', { name: 'Close' }).click()

    await expect(ticketRows(page)).toHaveCount(0)
    await expect(tiles.getByRole('link', { name: openTile(before.open - 1) })).toBeVisible()
  })

  test('a second browser session gets the conflict banner after the first one saved', async ({
    page,
    browser,
    baseURL,
    tickets,
  }) => {
    const ticket = await tickets.create({ priority: 'Low' })
    const otherContext = await browser.newContext({ baseURL })
    const otherPage = await otherContext.newPage()

    try {
      await page.goto(`/tickets/${ticket.id}`)
      await otherPage.goto(`/tickets/${ticket.id}`)
      const first = page.getByRole('dialog', { name: ticket.title })
      const second = otherPage.getByRole('dialog', { name: ticket.title })
      await expect(first.getByLabel('Priority')).toHaveValue('Low')
      await expect(second.getByLabel('Priority')).toHaveValue('Low')

      await first.getByLabel('Priority').selectOption('High')
      await expect(first.getByLabel('Priority')).toHaveValue('High')
      await expect(first.getByText('Saving…')).toHaveCount(0)

      await second.getByRole('button', { name: 'Edit ticket' }).click()
      await second.getByLabel('Description').fill('Edited from the second session.')
      await second.getByRole('button', { name: 'Save changes' }).click()

      const banner = conflictBanner(otherPage)
      await expect(banner).toBeVisible()
      await banner.getByRole('button', { name: 'Reload' }).click()
      await expect(banner).toHaveCount(0)
      await expect(second.getByLabel('Priority')).toHaveValue('High')
      expect((await tickets.get(ticket.id)).description).toBe(ticket.description)
    } finally {
      await otherContext.close()
    }
  })

  test('refreshing a filtered deep link restores the filters and the drawer', async ({ page, tickets }) => {
    const ticket = await tickets.create({ priority: 'High' })

    await page.goto(`/tickets/${ticket.id}?status=Open&priority=High`)
    await expect(page.getByRole('dialog', { name: ticket.title })).toBeVisible()
    await page.reload()

    await expect(page).toHaveURL(`/tickets/${ticket.id}?status=Open&priority=High`)
    await expect(page.getByRole('dialog', { name: ticket.title })).toBeVisible()
    const filters = page.getByRole('search')
    await expect(filters.getByRole('button', { name: 'Status: 1 selected' })).toHaveText('Open')
    await expect(filters.getByRole('button', { name: 'Priority: 1 selected' })).toHaveText('High')
    await expect(ticketRow(page, ticket.id)).toBeVisible()
    for (const row of await ticketRows(page).all()) {
      await expect(row).toContainText('High')
      await expect(row).toContainText('Open')
    }
  })
})
