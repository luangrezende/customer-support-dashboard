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

export interface WorkloadRow {
  /** A team member, or the unassigned bucket. */
  assignee: string | null
  open: number
  atRisk: number
  breached: number
}

export interface TrendPoint {
  /** UTC calendar day, YYYY-MM-DD. */
  date: string
  created: number
  resolved: number
}

export interface TicketOverview {
  open: number
  inProgress: number
  resolvedToday: number
  createdToday: number
  unassigned: number
  atRisk: number
  breached: number
  needsAttention: number
  byPriority: { low: number; medium: number; high: number }
  workload: WorkloadRow[]
  trend: TrendPoint[]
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

/**
 * Only changed fields are sent; `assignee: null` unassigns the ticket and a null customer name or
 * email clears it, as long as the ticket keeps the other one.
 */
export interface UpdateTicketRequest {
  version: number
  title?: string
  description?: string
  customerName?: string | null
  customerEmail?: string | null
  status?: TicketStatus
  priority?: TicketPriority
  category?: TicketCategory
  assignee?: string | null
}

export type TicketChanges = Omit<UpdateTicketRequest, 'version'>

export interface VersionedId {
  id: number
  version: number
}

/** All or nothing: one stale version rejects the whole batch with 409. */
export interface BulkUpdateRequest {
  items: VersionedId[]
  status?: TicketStatus
  priority?: TicketPriority
  assignee?: string | null
}

export interface BulkUpdateResult {
  updated: TicketSummary[]
}

export interface CreateCommentRequest {
  body: string
}
