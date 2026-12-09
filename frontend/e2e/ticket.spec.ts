import type { UpdateTicketRequest } from '../src/types/ticket.ts'
import { conflictBanner, expect, MANAGER, test, ticketRow, ticketRows, toast, uniqueToken } from './support/fixtures.ts'

test.describe('ticket detail', () => {
  test('opens from the list by click', async ({ page, tickets }) => {
    const ticket = await tickets.create()

    await page.goto(`/?q=${ticket.title}`)
    await expect(ticketRows(page)).toHaveCount(1)
    await page.getByRole('button', { name: ticket.title }).click()

    await expect(page).toHaveURL(new RegExp(`/tickets/${ticket.id}\\?`))
    const drawer = page.getByRole('dialog', { name: ticket.title })
    await expect(drawer).toBeVisible()
    await expect(drawer.getByText(ticket.description)).toBeVisible()
    await expect(drawer.getByLabel('Priority')).toHaveValue('Medium')

    await drawer.getByRole('button', { name: 'Close' }).click()
    await expect(page).not.toHaveURL(/\/tickets\//)
    await expect(page.getByRole('dialog')).toHaveCount(0)
  })

  test('opens from a deep link and reports a missing ticket', async ({ page, tickets }) => {
    const ticket = await tickets.create()

    await page.goto(`/tickets/${ticket.id}`)
    const drawer = page.getByRole('dialog', { name: ticket.title })
    await expect(drawer).toBeVisible()
    await expect(drawer.getByText(`#${ticket.id}`, { exact: true })).toBeVisible()

    await page.goto('/tickets/99999999')
    await expect(page.getByText('This ticket does not exist')).toBeVisible()
    await page.getByRole('button', { name: 'Back to tickets' }).click()
    await expect(page.getByRole('dialog')).toHaveCount(0)
  })

  test('changes priority inline and shows it in the list without a reload', async ({ page, tickets }) => {
    const ticket = await tickets.create({ priority: 'Low' })

    await page.goto(`/?q=${ticket.title}`)
    await page.evaluate(() => {
      ;(window as unknown as { __noReload: boolean }).__noReload = true
    })
    await page.getByRole('button', { name: ticket.title }).click()
    const drawer = page.getByRole('dialog', { name: ticket.title })

    await drawer.getByLabel('Priority').selectOption('High')
    await expect(drawer.getByLabel('Priority')).toHaveValue('High')
    await expect(drawer.getByText('Saving…')).toHaveCount(0)
    await drawer.getByRole('button', { name: 'Close' }).click()

    await expect(ticketRow(page, ticket.id)).toContainText('High')
    expect(await page.evaluate(() => (window as unknown as { __noReload?: boolean }).__noReload)).toBe(true)
    expect((await tickets.get(ticket.id)).priority).toBe('High')
  })

  test('adds a comment with its author and time', async ({ page, tickets }) => {
    const ticket = await tickets.create()
    const body = `Looking into this now (${uniqueToken()}).`

    await page.goto(`/tickets/${ticket.id}`)
    const drawer = page.getByRole('dialog', { name: ticket.title })
    await drawer.getByLabel('Add a comment').fill(body)
    await drawer.getByRole('button', { name: 'Comment' }).click()

    const comment = drawer.getByRole('article').filter({ hasText: body })
    await expect(comment).toBeVisible()
    await expect(comment).toContainText(MANAGER)
    await expect(comment.locator('time')).toHaveText('just now')
    await expect(comment.locator('time')).toHaveAttribute('datetime', /^\d{4}-\d{2}-\d{2}T/)
    await expect(drawer.getByLabel('Add a comment')).toHaveValue('')

    const saved = (await tickets.get(ticket.id)).comments
    expect(saved).toHaveLength(1)
    expect(saved[0]).toMatchObject({ author: MANAGER, body })
  })

  test('takes the comment author from the person the session acts as', async ({ page, tickets }) => {
    const ticket = await tickets.create()

    await page.goto(`/tickets/${ticket.id}`)
    await page.getByLabel('Acting as').selectOption('Ben Carter')
    const drawer = page.getByRole('dialog', { name: ticket.title })
    await drawer.getByLabel('Add a comment').fill('Picking this up.')
    await drawer.getByRole('button', { name: 'Comment' }).click()

    await expect(drawer.getByRole('article').filter({ hasText: 'Picking this up.' })).toContainText('Ben Carter')
    expect((await tickets.get(ticket.id)).comments[0]?.author).toBe('Ben Carter')
  })

  test('edits title and description through the form', async ({ page, tickets }) => {
    const ticket = await tickets.create()
    const title = `Renamed ${uniqueToken()}`

    await page.goto(`/tickets/${ticket.id}`)
    const drawer = page.getByRole('dialog', { name: ticket.title })
    await drawer.getByRole('button', { name: 'Edit ticket' }).click()
    await drawer.getByLabel('Title').fill(title)
    await drawer.getByLabel('Description').fill('Rewritten description.')
    await drawer.getByRole('button', { name: 'Save changes' }).click()

    await expect(toast(page, 'Ticket updated.')).toBeVisible()
    const updated = page.getByRole('dialog', { name: title })
    await expect(updated.getByText('Rewritten description.')).toBeVisible()
    await expect(updated.getByRole('button', { name: 'Edit ticket' })).toBeEnabled()

    const saved = await tickets.get(ticket.id)
    expect(saved.title).toBe(title)
    expect(saved.description).toBe('Rewritten description.')
  })

  test('saves a ticket that only has an email without sending a blank customer name', async ({ page, tickets }) => {
    const ticket = await tickets.create({ customerName: undefined, customerEmail: `only.${uniqueToken()}@example.com` })
    expect(ticket.customerName).toBeNull()
    const patches: UpdateTicketRequest[] = []
    page.on('request', (request) => {
      if (request.method() === 'PATCH') patches.push(request.postDataJSON() as UpdateTicketRequest)
    })

    await page.goto(`/tickets/${ticket.id}`)
    const drawer = page.getByRole('dialog', { name: ticket.title })
    await drawer.getByRole('button', { name: 'Edit ticket' }).click()
    await expect(drawer.getByLabel('Customer name')).toHaveValue('')
    await drawer.getByLabel('Description').fill('Only the description changed.')
    await drawer.getByRole('button', { name: 'Save changes' }).click()

    await expect(toast(page, 'Ticket updated.')).toBeVisible()
    expect(patches).toHaveLength(1)
    expect(Object.keys(patches[0] ?? {}).sort()).toEqual(['description', 'version'])
    const saved = await tickets.get(ticket.id)
    expect(saved.customerName).toBeNull()
    expect(saved.description).toBe('Only the description changed.')
  })

  test('clears the customer name when an email remains', async ({ page, tickets }) => {
    const ticket = await tickets.create()
    const patches: unknown[] = []
    page.on('request', (request) => {
      if (request.method() === 'PATCH') patches.push(request.postDataJSON())
    })

    await page.goto(`/tickets/${ticket.id}`)
    const drawer = page.getByRole('dialog', { name: ticket.title })
    await drawer.getByRole('button', { name: 'Edit ticket' }).click()
    await drawer.getByLabel('Customer name').fill('')
    await drawer.getByRole('button', { name: 'Save changes' }).click()

    await expect(toast(page, 'Ticket updated.')).toBeVisible()
    expect(patches).toEqual([{ version: ticket.version, customerName: null }])
    const saved = await tickets.get(ticket.id)
    expect(saved.customerName).toBeNull()
    expect(saved.customerEmail).toBe(ticket.customerEmail)
  })

  test('does not allow clearing both the customer name and the email', async ({ page, tickets }) => {
    const ticket = await tickets.create()
    const patches: unknown[] = []
    page.on('request', (request) => {
      if (request.method() === 'PATCH') patches.push(request.postDataJSON())
    })

    await page.goto(`/tickets/${ticket.id}`)
    const drawer = page.getByRole('dialog', { name: ticket.title })
    await drawer.getByRole('button', { name: 'Edit ticket' }).click()
    await drawer.getByLabel('Customer name').fill('')
    await drawer.getByLabel('Customer email').fill('')
    await drawer.getByRole('button', { name: 'Save changes' }).click()

    await expect(drawer.getByLabel('Customer email')).toHaveAccessibleDescription('Keep a customer name or an email.')
    expect(patches).toHaveLength(0)
    const saved = await tickets.get(ticket.id)
    expect(saved.customerName).toBe('Taylor Example')
    expect(saved.customerEmail).toBe(ticket.customerEmail)
  })

  test('shows the conflict banner when the edit form saves over a newer version', async ({ page, request, tickets }) => {
    const ticket = await tickets.create()

    await page.goto(`/tickets/${ticket.id}`)
    const drawer = page.getByRole('dialog', { name: ticket.title })
    await expect(drawer.getByLabel('Priority')).toBeVisible()

    const elsewhere = await request.patch(`/api/tickets/${ticket.id}`, {
      data: { version: ticket.version, title: `Changed elsewhere ${uniqueToken()}` },
    })
    expect(elsewhere.status()).toBe(200)
    const newer = (await elsewhere.json()) as { title: string }

    await drawer.getByRole('button', { name: 'Edit ticket' }).click()
    await drawer.getByLabel('Description').fill('My edit, made on a stale copy.')
    await drawer.getByRole('button', { name: 'Save changes' }).click()

    const banner = conflictBanner(page)
    await expect(banner).toBeVisible()
    await expect(banner).toContainText('This ticket changed since you opened it')
    await banner.getByRole('button', { name: 'Reload' }).click()

    await expect(banner).toHaveCount(0)
    await expect(page.getByRole('dialog', { name: newer.title })).toBeVisible()
    expect((await tickets.get(ticket.id)).description).toBe(ticket.description)
  })

  test('shows the conflict banner when an inline change is stale', async ({ page, request, tickets }) => {
    const ticket = await tickets.create({ priority: 'Low' })

    await page.goto(`/tickets/${ticket.id}`)
    const drawer = page.getByRole('dialog', { name: ticket.title })
    await expect(drawer.getByLabel('Priority')).toHaveValue('Low')
    await request.patch(`/api/tickets/${ticket.id}`, { data: { version: ticket.version, category: 'Billing' } })

    await drawer.getByLabel('Priority').selectOption('High')

    const banner = conflictBanner(page)
    await expect(banner).toBeVisible()
    await expect(banner).toContainText('This ticket changed since you opened it')
    await expect(banner.getByRole('button', { name: 'Reload' })).toBeFocused()
    await expect(banner).toBeInViewport()
    await banner.getByRole('button', { name: 'Reload' }).click()
    await expect(banner).toHaveCount(0)
    await expect(drawer.getByLabel('Priority')).toHaveValue('Low')
    await expect(drawer.getByLabel('Category')).toHaveValue('Billing')

    const changes = drawer.getByRole('status').filter({ hasText: /changed Category to Billing\./ })
    await expect(changes).toBeVisible()
    await changes.getByRole('button', { name: 'Set Priority to High again' }).click()
    await expect(drawer.getByLabel('Priority')).toHaveValue('High')
    await expect(changes).toHaveCount(0)
    expect((await tickets.get(ticket.id)).priority).toBe('High')
  })

  test('deletes a ticket after confirmation', async ({ page, tickets }) => {
    const ticket = await tickets.create()

    await page.goto(`/?q=${ticket.title}`)
    await page.getByRole('button', { name: ticket.title }).click()
    await page.getByRole('dialog', { name: ticket.title }).getByRole('button', { name: 'Delete ticket' }).click()

    const confirm = page.getByRole('dialog', { name: `Delete ticket #${ticket.id}?` })
    await expect(confirm).toBeVisible()
    await expect(confirm).toContainText(`“${ticket.title}” will be removed. This can't be undone.`)
    await confirm.getByRole('button', { name: 'Delete ticket' }).click()

    await expect(toast(page, `Ticket #${ticket.id} deleted.`)).toBeVisible()
    await expect(page.getByRole('dialog')).toHaveCount(0)
    await expect(page.getByText('No tickets match these filters')).toBeVisible()
    await expect(ticketRow(page, ticket.id)).toHaveCount(0)
    expect((await page.request.get(`/api/tickets/${ticket.id}`)).status()).toBe(404)
  })

  test('opens straight into the edit form from the list link and drops the flag', async ({ page, tickets }) => {
    const ticket = await tickets.create()

    await page.goto(`/tickets/${ticket.id}?status=Open&edit=1`)
    const drawer = page.getByRole('dialog', { name: ticket.title })
    await expect(drawer.getByLabel('Title')).toHaveValue(ticket.title)
    await expect(drawer.getByLabel('Title')).toBeFocused()
    await expect(page).toHaveURL(`/tickets/${ticket.id}?status=Open`)
    await expect(drawer.getByRole('button', { name: 'Save changes' })).toBeVisible()
  })

  test('asks before a comment draft is thrown away', async ({ page, tickets }) => {
    const ticket = await tickets.create()

    await page.goto(`/tickets/${ticket.id}`)
    const drawer = page.getByRole('dialog', { name: ticket.title })
    await drawer.getByLabel('Add a comment').fill('Half-written reply')
    await drawer.getByRole('button', { name: 'Close' }).click()

    const prompt = page.getByRole('dialog', { name: 'Discard your comment?' })
    await expect(prompt).toBeVisible()
    await prompt.getByRole('button', { name: 'Keep writing' }).click()
    await expect(page).toHaveURL(new RegExp(`/tickets/${ticket.id}`))
    await expect(drawer.getByLabel('Add a comment')).toHaveValue('Half-written reply')

    await page.keyboard.press('Escape')
    await page.getByRole('dialog', { name: 'Discard your comment?' }).getByRole('button', { name: 'Discard comment' }).click()
    await expect(page.getByRole('dialog')).toHaveCount(0)
    await expect(page).not.toHaveURL(/\/tickets\//)
  })

  test('stays open when a text selection is dragged out onto the backdrop', async ({ page, tickets }) => {
    const ticket = await tickets.create()

    await page.goto(`/tickets/${ticket.id}`)
    const drawer = page.getByRole('dialog', { name: ticket.title })
    const title = drawer.getByRole('heading', { name: ticket.title })
    const box = await title.boundingBox()
    if (!box) throw new Error('The ticket title has no box')
    await page.mouse.move(box.x + box.width - 4, box.y + box.height / 2)
    await page.mouse.down()
    await page.mouse.move(8, box.y + box.height / 2, { steps: 5 })
    await page.mouse.up()

    await expect(drawer).toBeVisible()
    await expect(page).toHaveURL(new RegExp(`/tickets/${ticket.id}`))
  })

  test('writes a drafted reply into the comment box and summarizes the ticket', async ({ page, tickets }) => {
    const ticket = await tickets.create()

    await page.goto(`/tickets/${ticket.id}`)
    const drawer = page.getByRole('dialog', { name: ticket.title })
    await drawer.getByRole('button', { name: 'Summarize' }).click()
    await expect(drawer.getByText('Next step:')).toBeVisible()

    await drawer.getByLabel('Add a comment').fill('First line.')
    await drawer.getByRole('button', { name: 'Draft reply' }).click()
    await expect(drawer.getByText('Drafted by built-in rules. Review and edit before posting.')).toBeVisible()
    await expect(drawer.getByLabel('Add a comment')).toHaveValue(/^First line\.\n\nHi Taylor,/)
  })
})
