import { fileURLToPath } from 'node:url'
import type { PagedResult, TicketSummary } from '../src/types/ticket.ts'
import { expect, test, ticketRows } from './support/fixtures.ts'

const OUT = fileURLToPath(new URL('../../docs/screenshots/', import.meta.url))
const shot = (name: string) => `${OUT}${name}.png`

test.describe('README screenshots', () => {
  test('dashboard', async ({ page }) => {
    await page.goto('/')
    await expect(ticketRows(page)).toHaveCount(25)
    await expect(page.getByRole('navigation', { name: 'Overview' }).getByRole('link', { name: /^Open\s+\d+/ })).toBeVisible()
    await expect(page.getByRole('heading', { name: 'Workload' })).toBeVisible()
    await page.screenshot({ path: shot('dashboard'), fullPage: true, clip: { x: 0, y: 0, width: 1440, height: 1300 }, animations: 'disabled' })
  })

  test('ticket detail with assist', async ({ page, request }) => {
    const list = (await (await request.get('/api/tickets?status=InProgress&pageSize=100')).json()) as PagedResult<TicketSummary>
    const ticket = list.items.find((item) => item.commentCount >= 3 && item.assignee) ?? list.items[0]!

    await page.goto(`/tickets/${ticket.id}`)
    const drawer = page.getByRole('dialog', { name: ticket.title })
    await drawer.getByRole('button', { name: 'Summarize' }).click()
    await expect(drawer.getByRole('heading', { name: 'Summary' })).toBeVisible()
    await drawer.getByRole('button', { name: 'Draft reply' }).click()
    await expect(drawer.getByRole('heading', { name: 'Suggested reply' })).toBeVisible()
    await expect(drawer.getByText('Rules', { exact: true }).first()).toBeVisible()
    // The drawer scrolls inside its own container; bring Assist and the first comments into view.
    await drawer.getByRole('heading', { name: 'Assist' }).evaluate((heading) => heading.closest('section')?.scrollIntoView({ block: 'start' }))
    await expect(drawer.getByRole('article').first()).toBeInViewport()
    await page.screenshot({ path: shot('ticket-detail'), animations: 'disabled' })
  })

  test('needs attention', async ({ page }) => {
    await page.goto('/')
    await page.getByRole('navigation', { name: 'Ticket views' }).getByRole('link', { name: /^Needs attention/ }).click()
    await expect(page).toHaveURL(/attention=true/)
    await expect(ticketRows(page).first()).toBeVisible()
    await page.screenshot({ path: shot('needs-attention'), animations: 'disabled' })
  })

  test('new ticket with triage suggestion', async ({ page }) => {
    await page.goto('/')
    await page.getByRole('button', { name: 'New ticket', exact: true }).click()
    const dialog = page.getByRole('dialog', { name: 'New ticket', exact: true })
    await dialog.getByLabel('Title').fill('Charged twice for the Team plan')
    await dialog.getByLabel('Description').fill('We were charged twice on the 1st. Please refund the duplicate payment as soon as possible, this is urgent.')
    await dialog.getByLabel('Customer name').fill('Priya Nair')
    await dialog.getByLabel('Customer email').fill('priya.nair@example.com')
    await dialog.getByRole('button', { name: /Suggest priority/ }).click()
    await expect(dialog.getByText('Suggested:')).toBeVisible()
    await page.screenshot({ path: shot('new-ticket-triage'), animations: 'disabled' })
  })
})

test.describe('README screenshots on a phone', () => {
  test.use({ viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true })

  test('mobile', async ({ page }) => {
    await page.goto('/')
    await expect(page.getByRole('list', { name: 'Tickets' }).getByRole('listitem').first()).toBeVisible()
    await page.screenshot({ path: shot('mobile'), animations: 'disabled' })
  })
})
