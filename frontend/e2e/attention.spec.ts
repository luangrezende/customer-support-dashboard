import type { PagedResult, TicketOverview, TicketSummary } from '../src/types/ticket.ts'
import { expect, test, ticketRows, ticketTable } from './support/fixtures.ts'

const PRIORITY_RANK: Record<string, number> = { High: 3, Medium: 2, Low: 1 }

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

  // Cells are read through their column header, so a new or reordered column cannot shift the data.
  const rows = await ticketTable(page).evaluate((table) => {
    const headers = [...table.querySelectorAll('thead th')].map((th) => th.textContent?.trim() ?? '')
    const cell = (row: Element, column: string) => row.querySelectorAll('td')[headers.indexOf(column)]?.textContent?.trim() ?? ''
    return [...table.querySelectorAll('tbody tr')].map((row) => ({
      priority: cell(row, 'Priority'),
      assignee: cell(row, 'Assignee'),
      sla: cell(row, 'SLA due'),
      reason: cell(row, 'Ticket'),
    }))
  })
  expect(rows).toHaveLength(Math.min(overview.needsAttention, 25))
  for (const row of rows) {
    const late = /Breached|At risk/.test(row.sla)
    const unownedHigh = row.priority === 'High' && row.assignee === 'Unassigned'
    expect(late || unownedHigh, JSON.stringify(row)).toBe(true)
    expect(row.reason).toMatch(/Breached|At risk|High · unassigned/)
  }

  // The view ranks by priority, highest first.
  await expect(page).toHaveURL(/[?&]sort=priority/)
  const ranks = rows.map((row) => PRIORITY_RANK[/\b(High|Medium|Low)\b/.exec(row.priority)?.[1] ?? ''] ?? 0)
  expect(ranks.every((rank) => rank > 0)).toBe(true)
  expect(ranks).toEqual([...ranks].sort((a, b) => b - a))

  const everything = (await (await request.get('/api/tickets?pageSize=100')).json()) as PagedResult<TicketSummary>
  expect(everything.total).toBeGreaterThan(overview.needsAttention)
})
