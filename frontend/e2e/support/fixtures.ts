import { randomUUID } from 'node:crypto'
import { expect, test as base, type APIRequestContext, type Locator, type Page } from '@playwright/test'
import type { CreateTicketRequest, TicketDetail } from '../../src/types/ticket.ts'

export const MANAGER = 'Support Manager'

export function uniqueToken(): string {
  return randomUUID().slice(0, 8)
}

export class Tickets {
  private readonly created = new Set<number>()

  private readonly request: APIRequestContext

  constructor(request: APIRequestContext) {
    this.request = request
  }

  /** Creates a ticket through the API; it is removed again when the test ends. */
  async create(overrides: Partial<CreateTicketRequest> & { token?: string } = {}): Promise<TicketDetail> {
    const { token = uniqueToken(), ...fields } = overrides
    const response = await this.request.post('/api/tickets', {
      headers: { 'X-Actor': MANAGER },
      data: {
        title: `E2E ticket ${token}`,
        description: `Created by the end-to-end suite (${token}).`,
        customerName: 'Taylor Example',
        customerEmail: `taylor.${token}@example.com`,
        priority: 'Medium',
        ...fields,
      },
    })
    expect(response.status()).toBe(201)
    const ticket = (await response.json()) as TicketDetail
    this.created.add(ticket.id)
    return ticket
  }

  async createMany(count: number, token: string, overrides: Partial<CreateTicketRequest> = {}): Promise<TicketDetail[]> {
    const tickets: TicketDetail[] = []
    for (let index = 1; index <= count; index++) {
      tickets.push(await this.create({ ...overrides, title: `E2E bulk ${index} ${token}`, token }))
    }
    return tickets
  }

  track(id: number): void {
    this.created.add(id)
  }

  async get(id: number): Promise<TicketDetail> {
    const response = await this.request.get(`/api/tickets/${id}`)
    expect(response.status()).toBe(200)
    return (await response.json()) as TicketDetail
  }

  async cleanup(): Promise<void> {
    for (const id of this.created) {
      const response = await this.request.get(`/api/tickets/${id}`)
      if (!response.ok()) continue
      const { version } = (await response.json()) as TicketDetail
      await this.request.delete(`/api/tickets/${id}?version=${version}`)
    }
  }
}

export const test = base.extend<{ tickets: Tickets }>({
  tickets: async ({ request }, use) => {
    const tickets = new Tickets(request)
    await use(tickets)
    await tickets.cleanup()
  },
})

export { expect }

export function ticketTable(page: Page): Locator {
  return page.getByRole('table', { name: 'Tickets', exact: true })
}

/** Data rows only: the table has a header row group and a body row group. */
export function ticketRows(page: Page): Locator {
  return ticketTable(page).getByRole('rowgroup').nth(1).getByRole('row')
}

export function ticketRow(page: Page, id: number): Locator {
  return ticketRows(page).filter({ has: page.getByRole('checkbox', { name: `Select ticket #${id}` }) })
}

export function drawer(page: Page): Locator {
  return page.getByRole('dialog').first()
}

export function toast(page: Page, text: string | RegExp): Locator {
  // The visible toast; announcements go through separate sr-only live regions.
  return page.getByRole('region', { name: 'Notifications' }).getByRole('listitem').filter({ hasText: text })
}

/** The amber banner shown when the open ticket changed on the server. */
export function conflictBanner(page: Page): Locator {
  return page
    .getByRole('dialog')
    .first()
    .getByRole('alert')
    .filter({ has: page.getByRole('button', { name: 'Reload' }) })
}

/** Accessible name of the "N open" link in the overview's Open backlog cell. */
export function openTile(count: number): RegExp {
  return new RegExp(String.raw`^${count} open$`)
}

/** The row menu of a ticket in the table. */
export function rowMenu(page: Page, id: number): Locator {
  return page.getByRole('button', { name: `Actions for ticket #${id}`, exact: true })
}
