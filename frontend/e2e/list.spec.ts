import type { PagedResult, TicketOverview, TicketSummary } from '../src/types/ticket.ts'
import { expect, test, ticketRows, ticketTable } from './support/fixtures.ts'

const PRIORITY_RANK: Record<string, number> = { High: 3, Medium: 2, Low: 1 }

test.describe('ticket list', () => {
  test('loads with overview tiles that match the API', async ({ page, request }) => {
    const overview = (await (await request.get('/api/tickets/overview')).json()) as TicketOverview

    await page.goto('/')

    await expect(page.getByRole('heading', { name: 'Tickets', level: 1 })).toBeVisible()
    await expect(ticketTable(page)).toBeVisible()
    await expect(ticketRows(page)).toHaveCount(25)

    const tiles = page.getByRole('navigation', { name: 'Overview' })
    await expect(tiles.getByRole('link')).toHaveCount(9)
    const expected: Record<string, number> = {
      'Needs attention': overview.needsAttention,
      Open: overview.open,
      'In progress': overview.inProgress,
      'High priority': overview.byPriority.high,
      'At risk': overview.atRisk,
      Breached: overview.breached,
      Unassigned: overview.unassigned,
    }
    for (const [label, value] of Object.entries(expected)) {
      await expect(tiles.getByRole('link', { name: new RegExp(String.raw`^${label}\s+${value}\b`) })).toBeVisible()
    }

    const total = ((await (await request.get('/api/tickets')).json()) as PagedResult<TicketSummary>).total
    await expect(page.getByRole('navigation', { name: 'Pagination' })).toContainText(`of ${total} tickets`)
  })

  test('sorts by priority and keeps the order in the URL', async ({ page }) => {
    await page.goto('/')
    await expect(ticketRows(page)).toHaveCount(25)

    await ticketTable(page).getByRole('button', { name: 'Priority' }).click()

    await expect(page).toHaveURL(/[?&]sort=priority/)
    await expect(page.getByRole('columnheader', { name: 'Priority' })).toHaveAttribute('aria-sort', 'descending')
    await expect(ticketRows(page).first()).toContainText('High')

    const labels = await ticketRows(page).evaluateAll((rows) =>
      rows.map((row) => /\b(High|Medium|Low)\b/.exec(row.querySelectorAll('td')[4]?.textContent ?? '')?.[1] ?? ''),
    )
    const ranks = labels.map((label) => PRIORITY_RANK[label] ?? 0)
    expect(ranks.every((rank) => rank > 0)).toBe(true)
    expect(ranks).toEqual([...ranks].sort((a, b) => b - a))

    await ticketTable(page).getByRole('button', { name: 'Priority' }).click()
    await expect(page.getByRole('columnheader', { name: 'Priority' })).toHaveAttribute('aria-sort', 'ascending')
    await expect(ticketRows(page).first()).toContainText('Low')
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

  test('shows a message when nothing matches', async ({ page }) => {
    await page.goto('/?q=zzz-no-such-ticket')

    await expect(page.getByText('No tickets match these filters')).toBeVisible()
    await page.getByRole('button', { name: 'Clear filters' }).first().click()
    await expect(ticketRows(page)).toHaveCount(25)
  })
})
