import type { SlaState, TicketCategory, TicketPriority, TicketStatus } from './ticket'

export type SortField = 'createdAt' | 'updatedAt' | 'priority' | 'status' | 'dueAt'
export type SortDirection = 'asc' | 'desc'

/** Query parameters of GET /api/tickets; the list URL uses the same names. */
export interface TicketQuery {
  status: TicketStatus[]
  priority: TicketPriority[]
  category: TicketCategory[]
  /** A team member's name, `unassigned`, or null for anyone. */
  assignee: string | null
  sla: SlaState[]
  q: string
  /** Quick view: breached, at-risk or unassigned high-priority tickets (the API's `attention=true`). */
  attention: boolean
  /** Inclusive UTC calendar days, YYYY-MM-DD. */
  createdFrom: string | null
  createdTo: string | null
  resolvedFrom: string | null
  resolvedTo: string | null
  sort: SortField
  dir: SortDirection
  page: number
  pageSize: number
}
