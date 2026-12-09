import { expect, test } from './support/fixtures.ts'

test.describe('mobile', () => {
  test('renders the ticket card list instead of the table', async ({ page }) => {
    await page.goto('/')

    const list = page.getByRole('list', { name: 'Tickets' })
    await expect(list).toBeVisible()
    await expect(list.getByRole('listitem')).toHaveCount(25)
    await expect(page.getByRole('table', { name: 'Tickets', exact: true })).toHaveCount(0)
    await expect(page.getByRole('navigation', { name: 'Overview' }).getByRole('link').first()).toBeVisible()
    await expect(list.getByRole('button', { name: /^Actions for ticket #\d+$/ }).first()).toBeVisible()
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(390)
  })

  test('folds Team & trend away until asked for', async ({ page }) => {
    await page.goto('/')
    const workload = page.getByRole('heading', { name: 'Team workload' })
    await expect(workload).toBeHidden()

    await page.getByText('Team & trend').click()
    await expect(workload).toBeVisible()

    await page.reload()
    await expect(page.getByRole('heading', { name: 'Team workload' })).toBeVisible()
  })

  test('opens the ticket drawer across the full width', async ({ page, tickets }) => {
    const ticket = await tickets.create()

    await page.goto(`/?q=${ticket.title}`)
    await page.getByRole('button', { name: new RegExp(ticket.title) }).click()

    const drawer = page.getByRole('dialog', { name: ticket.title })
    await expect(drawer).toBeVisible()
    const box = await drawer.boundingBox()
    expect(box?.x).toBe(0)
    expect(box?.width).toBe(390)
    await expect(drawer.getByLabel('Status')).toBeVisible()

    await drawer.getByRole('button', { name: 'Close' }).click()
    await expect(page.getByRole('dialog')).toHaveCount(0)
  })

  test('validates the new ticket form on a small screen', async ({ page }) => {
    await page.goto('/')
    await page.getByRole('button', { name: 'New ticket', exact: true }).click()
    const dialog = page.getByRole('dialog', { name: 'New ticket', exact: true })

    await dialog.getByRole('button', { name: 'Create ticket' }).click()

    await expect(dialog.getByLabel('Title')).toHaveAccessibleDescription('Add a title.')
  })
})
