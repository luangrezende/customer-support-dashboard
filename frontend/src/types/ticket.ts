export type TicketStatus = 'Open' | 'InProgress' | 'Resolved' | 'Closed'
export type TicketPriority = 'Low' | 'Medium' | 'High'
export type TicketCategory = 'General' | 'Billing' | 'Technical' | 'Account' | 'FeatureRequest'
export type SlaState = 'onTrack' | 'atRisk' | 'breached' | 'met'

interface TicketFields {
  id: number
  title: string
  customerName: string | null
  customerEmail: string | null
  status: TicketStatus
  priority: TicketPriority
  category: TicketCategory
  assignee: string | null
  createdAt: string
  updatedAt: string
  resolvedAt: string | null
  dueAt: string
  slaState: SlaState
  version: number
}

export interface TicketSummary extends TicketFields {
  commentCount: number
}

export interface TicketDetail extends TicketFields {
  description: string
  comments: Comment[]
  history: TicketEvent[]
}

export interface Comment {
  id: number
  ticketId: number
  author: string
  body: string
  createdAt: string
}

export type TicketEventKind = 'created' | 'updated' | 'commented' | 'deleted-comment'

export interface TicketEvent {
  id: number
  ticketId: number
  at: string
  actor: string
  kind: TicketEventKind
  field: string | null
  from: string | null
  to: string | null
}

export interface PagedResult<T> {
  items: T[]
  total: number
  page: number
  pageSize: number
}

export interface TicketOverview {
  open: number
  inProgress: number
  resolvedToday: number
  createdToday: number
  unassigned: number
  atRisk: number
  breached: number
  byPriority: { low: number; medium: number; high: number }
}

export interface CreateTicketRequest {
  title: string
  description: string
  customerName?: string
  customerEmail?: string
  priority: TicketPriority
  category?: TicketCategory
  assignee?: string
}

/** Omitted fields stay unchanged; an empty `assignee` unassigns the ticket. */
export interface UpdateTicketRequest {
  version: number
  title?: string
  description?: string
  customerName?: string
  customerEmail?: string
  status?: TicketStatus
  priority?: TicketPriority
  category?: TicketCategory
  assignee?: string
}

export type TicketChanges = Omit<UpdateTicketRequest, 'version'>

export interface BulkUpdateRequest {
  ids: number[]
  status?: TicketStatus
  priority?: TicketPriority
  assignee?: string
}

export interface BulkUpdateResult {
  updated: number
}

export interface CreateCommentRequest {
  author: string
  body: string
}
