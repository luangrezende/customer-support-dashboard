import type { PagedResult, TicketOverview, TicketSummary } from '../src/types/ticket.ts'
import { expect, test, ticketRows } from './support/fixtures.ts'

test('the "Needs attention" view lists only breached, at-risk or unassigned high-priority tickets', async ({
  page,
  request,
}) => {
  const overview = (await (await request.get('/api/tickets/overview')).json()) as TicketOverview
  expect(overview.needsAttention).toBeGreaterThan(0)

  await page.goto('/')
  const views = page.getByRole('navigation', { name: 'Ticket views' })
  await views.getByRole('link', { name: /^Needs attention/ }).click()

  await expect(page).toHaveURL(/[?&]attention=true/)
  await expect(views.getByRole('link', { name: /^Needs attention/ })).toHaveAttribute('aria-current', 'page')
  await expect(ticketRows(page)).toHaveCount(Math.min(overview.needsAttention, 25))

  const rows = await ticketRows(page).evaluateAll((all) =>
    all.map((row) => {
      const cells = row.querySelectorAll('td')
      return {
        priority: cells[4]?.textContent?.trim() ?? '',
        assignee: cells[5]?.textContent?.trim() ?? '',
        sla: cells[1]?.textContent?.trim() ?? '',
        reason: cells[2]?.textContent ?? '',
      }
    }),
  )
  for (const row of rows) {
    const late = /Breached|At risk/.test(row.sla)
    const unownedHigh = row.priority === 'High' && row.assignee === 'Unassigned'
    expect(late || unownedHigh, JSON.stringify(row)).toBe(true)
    expect(row.reason).toMatch(/Breached|At risk|High · unassigned/)
  }

  const everything = (await (await request.get('/api/tickets?pageSize=100')).json()) as PagedResult<TicketSummary>
  expect(everything.total).toBeGreaterThan(overview.needsAttention)
})
