import { expect, test, toast, uniqueToken } from './support/fixtures.ts'

test.describe('new ticket', () => {
  test('creates a ticket using the triage suggestion', async ({ page, tickets }) => {
    const title = `Payment failed at checkout, urgent ${uniqueToken()}`

    await page.goto('/')
    await page.getByRole('button', { name: 'New ticket', exact: true }).click()
    const dialog = page.getByRole('dialog', { name: 'New ticket', exact: true })
    await dialog.getByLabel('Title').fill(title)
    await dialog.getByLabel('Description').fill('The customer was charged twice and cannot finish the payment.')
    await dialog.getByLabel('Customer email').fill('buyer@example.com')

    await dialog.getByRole('button', { name: /Suggest priority/ }).click()

    await expect(dialog.getByText('Suggested: High · Billing.')).toBeVisible()
    await expect(dialog.getByText(/Suggested by built-in rules\./)).toBeVisible()
    await expect(dialog.getByLabel('Priority', { exact: true })).toHaveValue('Medium')
    await dialog.getByRole('button', { name: 'Apply', exact: true }).click()
    await expect(dialog.getByLabel('Priority', { exact: true })).toHaveValue('High')
    await expect(dialog.getByLabel('Category', { exact: true })).toHaveValue('Billing')
    await expect(dialog.getByRole('button', { name: 'Applied' })).toBeDisabled()

    await dialog.getByRole('button', { name: 'Create ticket' }).click()

    await expect(page).toHaveURL(/\/tickets\/\d+/)
    const id = Number(/\/tickets\/(\d+)/.exec(page.url())?.[1])
    tickets.track(id)
    await expect(toast(page, `Ticket #${id} created.`)).toBeVisible()
    const drawer = page.getByRole('dialog', { name: title })
    await expect(drawer).toBeVisible()
    await expect(drawer.getByLabel('Priority')).toHaveValue('High')
    await expect(drawer.getByLabel('Category')).toHaveValue('Billing')

    const saved = await tickets.get(id)
    expect(saved).toMatchObject({ title, priority: 'High', category: 'Billing', customerName: null })
  })

  test('shows a field error for an empty title', async ({ page }) => {
    await page.goto('/')
    await page.getByRole('button', { name: 'New ticket', exact: true }).click()
    const dialog = page.getByRole('dialog', { name: 'New ticket', exact: true })

    await dialog.getByRole('button', { name: 'Create ticket' }).click()

    const title = dialog.getByLabel('Title')
    await expect(title).toHaveAttribute('aria-invalid', 'true')
    await expect(title).toHaveAccessibleDescription('Add a title.')
    await expect(title).toBeFocused()
    await expect(dialog.getByLabel('Description')).toHaveAccessibleDescription('Describe the problem.')

    await title.fill('Printer is on fire')
    await expect(title).not.toHaveAttribute('aria-invalid', 'true')
  })

  test('puts the name-or-email error on the customer group', async ({ page }) => {
    await page.goto('/')
    await page.getByRole('button', { name: 'New ticket', exact: true }).click()
    const dialog = page.getByRole('dialog', { name: 'New ticket', exact: true })
    await dialog.getByLabel('Title').fill('Cannot export the report')
    await dialog.getByLabel('Description').fill('The export button does nothing.')

    await dialog.getByRole('button', { name: 'Create ticket' }).click()

    const name = dialog.getByLabel('Customer name')
    await expect(name).toBeFocused()
    await expect(name).toHaveAccessibleDescription('Add a customer name or email.')
    await expect(dialog.getByLabel('Customer email')).toHaveAccessibleDescription('Add a customer name or email.')
    await dialog.getByLabel('Customer email').fill('reports@example.com')
    await expect(name).not.toHaveAttribute('aria-invalid', 'true')
  })
})
