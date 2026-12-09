import type { Comment, TicketEvent } from '@/types/ticket'
import { CATEGORY_LABELS, STATUS_META } from './ticketMeta'

export type ActivityItem =
  | { type: 'comment'; key: string; at: string; comment: Comment }
  | { type: 'event'; key: string; at: string; event: TicketEvent }

/**
 * One chronological feed, oldest first. `commented` events are skipped because the comment
 * itself is already in the feed with its full text.
 */
export function buildActivity(comments: Comment[], history: TicketEvent[]): ActivityItem[] {
  const items: ActivityItem[] = [
    ...comments.map((comment) => ({ type: 'comment' as const, key: `c${comment.id}`, at: comment.createdAt, comment })),
    ...history
      .filter((event) => event.kind !== 'commented')
      .map((event) => ({ type: 'event' as const, key: `e${event.id}`, at: event.at, event })),
  ]
  return items.sort((a, b) => Date.parse(a.at) - Date.parse(b.at) || a.key.localeCompare(b.key))
}

const FIELD_LABELS: Record<string, string> = {
  status: 'status',
  priority: 'priority',
  title: 'title',
  description: 'description',
  category: 'category',
  assignee: 'assignee',
  customerName: 'customer name',
  customerEmail: 'customer email',
}

/** Sentence for a history entry, without the actor (rendered separately for emphasis). */
export function describeEvent(event: TicketEvent): string {
  switch (event.kind) {
    case 'created':
      return 'created the ticket'
    case 'commented':
      return 'commented'
    case 'deleted-comment':
      return 'deleted a comment'
    case 'updated':
      return describeUpdate(event)
  }
}

function describeUpdate({ field, from, to }: TicketEvent): string {
  if (field === 'description') return 'edited the description'
  if (field === 'assignee') {
    if (!to) return `unassigned ${from ?? 'the ticket'}`
    return from ? `reassigned from ${from} to ${to}` : `assigned to ${to}`
  }
  const label = (field && FIELD_LABELS[field]) ?? field ?? 'a field'
  const value = (raw: string | null) => (raw ? `“${displayValue(field, raw)}”` : 'empty')
  return `changed ${label} from ${value(from)} to ${value(to)}`
}

/** Comments carry only an author string, so the customer is recognised by the ticket's name or email. */
export function isCustomerAuthor(
  author: string,
  customer: { customerName: string | null; customerEmail: string | null },
): boolean {
  const normalized = author.trim().toLowerCase()
  if (!normalized) return false
  return [customer.customerName, customer.customerEmail].some((value) => value?.trim().toLowerCase() === normalized)
}

function displayValue(field: string | null, raw: string): string {
  if (field === 'status' && raw in STATUS_META) return STATUS_META[raw as keyof typeof STATUS_META].label
  if (field === 'category' && raw in CATEGORY_LABELS) return CATEGORY_LABELS[raw as keyof typeof CATEGORY_LABELS]
  return raw
}
