import type { TicketChanges, TicketDetail } from '@/types/ticket'
import { CATEGORY_LABELS, PRIORITY_META, STATUS_META } from './ticketMeta'

type Field = keyof TicketChanges

/** Fields compared after a conflict. A value is spelled out only where it is short and meaningful. */
const FIELDS: { key: Field; label: string; value?: (ticket: TicketDetail) => string }[] = [
  { key: 'status', label: 'Status', value: (t) => STATUS_META[t.status].label },
  { key: 'priority', label: 'Priority', value: (t) => PRIORITY_META[t.priority].label },
  { key: 'assignee', label: 'Assignee', value: (t) => t.assignee ?? 'Unassigned' },
  { key: 'category', label: 'Category', value: (t) => CATEGORY_LABELS[t.category] },
  { key: 'title', label: 'Title' },
  { key: 'description', label: 'Description' },
  { key: 'customerName', label: 'Customer name' },
  { key: 'customerEmail', label: 'Customer email' },
]

function joinList(items: string[]): string {
  if (items.length <= 1) return items.join('')
  return `${items.slice(0, -1).join(', ')} and ${items.at(-1)}`
}

/**
 * Says what a teammate changed between the copy the user had and the reloaded one, such as
 * "Ana Souza changed Status to Resolved and Title." The actor comes from the history entries the
 * reloaded copy has and the old one lacked; null means the two copies hold the same fields.
 */
export function describeTeammateChanges(before: TicketDetail, after: TicketDetail): string | null {
  const parts = FIELDS.filter(({ key }) => (before[key] ?? null) !== (after[key] ?? null)).map(({ label, value }) =>
    value ? `${label} to ${value(after)}` : label,
  )
  if (parts.length === 0) return null

  const known = new Set(before.history.map((event) => event.id))
  const actors = [
    ...new Set(
      after.history
        .filter((event) => !known.has(event.id) && event.kind === 'updated')
        .sort((a, b) => Date.parse(b.at) - Date.parse(a.at))
        .map((event) => event.actor),
    ),
  ]
  return `${actors.length ? joinList(actors) : 'A teammate'} changed ${joinList(parts)}.`
}

/** The part of a rejected change that the reloaded ticket does not already have, or null when nothing is left. */
export function remainingChanges(changes: TicketChanges, fresh: TicketDetail): TicketChanges | null {
  const left: TicketChanges = {}
  for (const { key } of FIELDS) {
    if (!(key in changes)) continue
    const wanted = changes[key] ?? null
    if (wanted !== (fresh[key] ?? null)) Object.assign(left, { [key]: changes[key] })
  }
  return Object.keys(left).length ? left : null
}

/** "Set Priority to Low" / "Unassign": the change as a short action phrase. */
export function describeChange(changes: TicketChanges): string {
  const parts = FIELDS.filter(({ key }) => key in changes).map(({ key, label }) => {
    switch (key) {
      case 'status':
        return `${label} to ${STATUS_META[changes.status!].label}`
      case 'priority':
        return `${label} to ${PRIORITY_META[changes.priority!].label}`
      case 'category':
        return `${label} to ${CATEGORY_LABELS[changes.category!]}`
      case 'assignee':
        return changes.assignee ? `${label} to ${changes.assignee}` : `${label} to Unassigned`
      default:
        return label
    }
  })
  return `Set ${joinList(parts)}`
}
