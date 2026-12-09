import type { PagedResult, TicketOverview, TicketSummary } from '../src/types/ticket.ts'
import { expect, openTile, rowMenu, test, ticketRow, ticketRows, ticketTable, toast, uniqueToken } from './support/fixtures.ts'

test.describe('ticket list', () => {
  test('loads with a summary band that matches the API', async ({ page, request }) => {
    const overview = (await (await request.get('/api/tickets/overview')).json()) as TicketOverview

    await page.goto('/')

    await expect(page.getByRole('heading', { name: 'Tickets', level: 1 })).toBeAttached()
    await expect(ticketTable(page)).toBeVisible()
    await expect(ticketRows(page)).toHaveCount(25)

    const band = page.getByRole('navigation', { name: 'Overview' })
    const figures: Record<string, number> = {
      'Needs attention': overview.needsAttention,
      Unassigned: overview.unassigned,
      'Open backlog': overview.open + overview.inProgress,
      'Resolved today': overview.resolvedToday,
    }
    for (const [label, value] of Object.entries(figures)) {
      await expect(band.getByRole('link', { name: new RegExp(String.raw`^${label}\s+${value}$`) })).toBeVisible()
    }
    for (const name of [
      `${overview.breached} breached`,
      `${overview.atRisk} at risk`,
      `${overview.inProgress} in progress`,
      `${overview.byPriority.high} high`,
      `${overview.createdToday} new ${overview.createdToday === 1 ? 'ticket' : 'tickets'}`,
    ]) {
      await expect(band.getByRole('link', { name, exact: true })).toBeVisible()
    }
    await expect(band.getByRole('link', { name: openTile(overview.open) })).toBeVisible()

    await band.getByRole('link', { name: `${overview.breached} breached`, exact: true }).click()
    await expect(page).toHaveURL(/sla=breached/)
    await expect(band.getByRole('link', { name: `${overview.breached} breached`, exact: true })).toHaveAttribute('aria-current', 'true')
    await page.goBack()

    const total = ((await (await request.get('/api/tickets')).json()) as PagedResult<TicketSummary>).total
    await expect(page.getByRole('navigation', { name: 'Pagination' })).toContainText(`of ${total} tickets`)
  })

  test('sorts by priority and keeps the order in the URL', async ({ page }) => {
    await page.goto('/')
    await expect(ticketRows(page)).toHaveCount(25)

    await ticketTable(page).getByRole('button', { name: 'Priority' }).click()

    await expect(page).toHaveURL(/[?&]sort=priority/)
    await expect(page.getByRole('columnheader', { name: 'Priority' })).toHaveAttribute('aria-sort', 'descending')
    // The table keeps the old rows (aria-busy) until the sorted page arrives, so read only once it settled.
    await expect(ticketTable(page)).not.toHaveAttribute('aria-busy', 'true')
    await expect(ticketRows(page).first()).toContainText('High')

    const priorityRanks = () =>
      ticketTable(page).evaluate((table) => {
        const column = [...table.querySelectorAll('thead th')].findIndex((th) => th.textContent?.trim() === 'Priority')
        return [...table.querySelectorAll('tbody tr')].map((row) => {
          const label = /\b(High|Medium|Low)\b/.exec(row.querySelectorAll('td')[column]?.textContent ?? '')?.[1] ?? ''
          return label === 'High' ? 3 : label === 'Medium' ? 2 : label === 'Low' ? 1 : 0
        })
      })
    await expect
      .poll(async () => {
        const ranks = await priorityRanks()
        return ranks.length > 0 && ranks.every((rank) => rank > 0) && ranks.every((rank, i) => i === 0 || ranks[i - 1]! >= rank)
      })
      .toBe(true)

    await ticketTable(page).getByRole('button', { name: 'Priority' }).click()
    await expect(page.getByRole('columnheader', { name: 'Priority' })).toHaveAttribute('aria-sort', 'ascending')
    await expect(ticketTable(page)).not.toHaveAttribute('aria-busy', 'true')
    await expect(ticketRows(page).first()).toContainText('Low')
    await expect
      .poll(async () => {
        const ranks = await priorityRanks()
        return ranks.length > 0 && ranks.every((rank) => rank > 0) && ranks.every((rank, i) => i === 0 || ranks[i - 1]! <= rank)
      })
      .toBe(true)
  })

  test('filters by status together with a search', async ({ page, request }) => {
    const expected = (await (await request.get('/api/tickets?status=InProgress&q=report')).json()) as PagedResult<TicketSummary>
    expect(expected.total).toBeGreaterThan(0)

    await page.goto('/')
    await expect(ticketRows(page)).toHaveCount(25)

    await page.getByRole('search').getByRole('button', { name: 'Status', exact: true }).click()
    await page.getByRole('checkbox', { name: 'In progress' }).check()
    await expect(page).toHaveURL(/status=InProgress/)

    await page.getByRole('searchbox', { name: 'Search tickets' }).fill('report')

    await expect(page).toHaveURL(/q=report/)
    await expect(page).toHaveURL(/status=InProgress/)
    await expect(ticketRows(page)).toHaveCount(expected.total)
    for (const row of await ticketRows(page).all()) {
      await expect(row).toContainText('In progress')
    }

    await page.getByRole('button', { name: 'Clear filters' }).click()
    await expect(page).not.toHaveURL(/q=report|status=/)
    await expect(ticketRows(page)).toHaveCount(25)
  })

  test('ticks a filter option when its name is clicked and keeps the list open', async ({ page }) => {
    await page.goto('/')
    await expect(ticketRows(page)).toHaveCount(25)
    await page.getByRole('search').getByRole('button', { name: 'Status', exact: true }).click()
    const options = page.getByRole('group', { name: 'Status' })

    // The words, not the box: the label is wider than its text, so this presses on plain text or empty space.
    await options.getByText('Resolved', { exact: true }).click()
    await expect(options.getByRole('checkbox', { name: 'Resolved' })).toBeChecked()
    await expect(page).toHaveURL(/status=Resolved/)

    await options.getByText('Closed', { exact: true }).click()
    await expect(options).toBeVisible()
    await expect(options.getByRole('checkbox', { name: 'Closed' })).toBeChecked()
    await expect(page).toHaveURL(/status=Resolved&status=Closed/)
  })

  test('deletes a ticket from the row menu without opening it', async ({ page, tickets }) => {
    const token = uniqueToken()
    const ticket = await tickets.create({ token })

    await page.goto(`/?q=${token}`)
    await rowMenu(page, ticket.id).click()
    await page.getByRole('menuitem', { name: 'Delete…' }).click()

    const dialog = page.getByRole('dialog', { name: `Delete ticket #${ticket.id}?` })
    await expect(dialog).toContainText(`“${ticket.title}” will be removed. This can't be undone.`)
    await expect(page).not.toHaveURL(/\/tickets\//)
    await dialog.getByRole('button', { name: 'Delete ticket' }).click()

    await expect(toast(page, `Ticket #${ticket.id} deleted.`)).toBeVisible()
    await expect(ticketRows(page)).toHaveCount(0)
    expect((await page.request.get(`/api/tickets/${ticket.id}`)).status()).toBe(404)
  })

  test('keeps the row when it changed before the delete was confirmed', async ({ page, request, tickets }) => {
    const token = uniqueToken()
    const ticket = await tickets.create({ token })

    await page.goto(`/?q=${token}`)
    await rowMenu(page, ticket.id).click()
    await page.getByRole('menuitem', { name: 'Delete…' }).click()
    await request.patch(`/api/tickets/${ticket.id}`, { data: { version: ticket.version, priority: 'High' } })
    await page.getByRole('dialog').getByRole('button', { name: 'Delete ticket' }).click()

    await expect(toast(page, `Ticket #${ticket.id} changed since the list loaded. Nothing was deleted.`)).toBeVisible()
    await expect(ticketRow(page, ticket.id)).toContainText('High')
  })

  test('opens the ticket for editing from the row menu', async ({ page, tickets }) => {
    const token = uniqueToken()
    const ticket = await tickets.create({ token })

    await page.goto(`/?q=${token}`)
    await rowMenu(page, ticket.id).click()
    await page.getByRole('menuitem', { name: 'Edit' }).click()

    await expect(page).toHaveURL(new RegExp(String.raw`/tickets/${ticket.id}\?`))
    await expect(page).toHaveURL(new RegExp(`q=${token}`))
    await expect(page.getByRole('dialog', { name: ticket.title })).toBeVisible()
  })

  test('drops values it ignored from a hand-edited link', async ({ page }) => {
    await page.goto('/?status=Nope&status=Open&page=abc&sort=bogus&pageSize=7')

    await expect(page).toHaveURL(/\/\?status=Open$/)
    await expect(ticketTable(page)).toBeVisible()
  })

  test('shows a message when nothing matches', async ({ page }) => {
    await page.goto('/?q=zzz-no-such-ticket')

    await expect(page.getByText('No tickets match these filters')).toBeVisible()
    await page.getByRole('button', { name: 'Clear filters' }).first().click()
    await expect(ticketRows(page)).toHaveCount(25)
  })
})
