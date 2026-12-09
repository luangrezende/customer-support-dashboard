import { drawer, expect, test, ticketRows, ticketTable } from './support/fixtures.ts'

const SERVER_ERROR = {
  status: 500,
  contentType: 'application/problem+json',
  body: JSON.stringify({ title: 'Internal error', status: 500, code: 'INTERNAL_ERROR' }),
}

test.describe('failure paths', () => {
  test('a failed list request shows an error state and Retry loads the rows', async ({ page }) => {
    let failed = false
    await page.route(/\/api\/tickets(\?.*)?$/, async (route) => {
      if (route.request().method() === 'GET' && !failed) {
        failed = true
        await route.fulfill(SERVER_ERROR)
        return
      }
      await route.fallback()
    })

    await page.goto('/')

    await expect(page.getByText("Couldn't load tickets")).toBeVisible()
    await page.getByRole('button', { name: 'Retry' }).click()

    await expect(ticketTable(page)).toBeVisible()
    await expect(ticketRows(page).first()).toBeVisible()
    await expect(page.getByText("Couldn't load tickets")).toBeHidden()
  })

  test('a failed ticket request shows an error in the drawer and Retry loads it', async ({ page, tickets }) => {
    const ticket = await tickets.create()
    let failed = false
    await page.route(new RegExp(String.raw`/api/tickets/${ticket.id}$`), async (route) => {
      if (route.request().method() === 'GET' && !failed) {
        failed = true
        await route.fulfill(SERVER_ERROR)
        return
      }
      await route.fallback()
    })

    await page.goto(`/tickets/${ticket.id}`)

    await expect(drawer(page).getByText("Couldn't load this ticket")).toBeVisible()
    await drawer(page).getByRole('button', { name: 'Retry' }).click()

    await expect(drawer(page).getByRole('heading', { name: ticket.title })).toBeVisible()
    await expect(drawer(page).getByText("Couldn't load this ticket")).toBeHidden()
  })
})
