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

  test('opens the new ticket form across the whole screen with its actions in view', async ({ page }) => {
    await page.goto('/')
    await page.getByRole('button', { name: 'New ticket', exact: true }).click()

    const dialog = page.getByRole('dialog', { name: 'New ticket', exact: true })
    await expect(dialog).toBeVisible()
    expect(await dialog.boundingBox()).toEqual({ x: 0, y: 0, width: 390, height: 844 })
    await expect(dialog.getByRole('button', { name: 'Create ticket' })).toBeInViewport({ ratio: 1 })
    await expect(dialog.getByRole('button', { name: 'Cancel' })).toBeInViewport({ ratio: 1 })
    expect(await page.evaluate(() => getComputedStyle(document.documentElement).overflow)).toBe('hidden')
  })

  test('keeps menus and panels inside the screen', async ({ page }) => {
    await page.goto('/')
    await expect(page.getByRole('list', { name: 'Tickets' })).toBeVisible()

    await page.getByRole('button', { name: 'Shortcuts and refresh' }).click()
    await expect(page.getByRole('dialog', { name: 'Shortcuts and refresh' })).toBeInViewport({ ratio: 1 })
    await page.keyboard.press('Escape')

    await page.getByRole('button', { name: /^Category/ }).click()
    await expect(page.getByRole('group', { name: 'Category' })).toBeInViewport({ ratio: 1 })
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(390)
    await page.keyboard.press('Escape')

    await page.getByRole('button', { name: /^Actions for ticket #\d+$/ }).first().click()
    await expect(page.locator('[role="menu"]:visible')).toBeInViewport({ ratio: 1 })
  })

  test('validates the new ticket form on a small screen', async ({ page }) => {
    await page.goto('/')
    await page.getByRole('button', { name: 'New ticket', exact: true }).click()
    const dialog = page.getByRole('dialog', { name: 'New ticket', exact: true })

    await dialog.getByRole('button', { name: 'Create ticket' }).click()

    await expect(dialog.getByLabel('Title')).toHaveAccessibleDescription('Add a title.')
  })
})
