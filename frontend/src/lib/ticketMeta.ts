import type { SortField } from '@/types/query'
import type { SlaState, TicketCategory, TicketPriority, TicketStatus } from '@/types/ticket'

interface Tone {
  label: string
  /** Badge surface: background, text and ring, all AA on white. */
  badge: string
  dot: string
}

export const STATUS_META: Record<TicketStatus, Tone> = {
  Open: { label: 'Open', badge: 'bg-sky-50 text-sky-800 ring-sky-600/25', dot: 'bg-sky-500' },
  InProgress: { label: 'In progress', badge: 'bg-amber-50 text-amber-800 ring-amber-600/25', dot: 'bg-amber-500' },
  Resolved: { label: 'Resolved', badge: 'bg-emerald-50 text-emerald-800 ring-emerald-600/25', dot: 'bg-emerald-500' },
  Closed: { label: 'Closed', badge: 'bg-slate-100 text-slate-700 ring-slate-500/25', dot: 'bg-slate-400' },
}

export const PRIORITY_META: Record<TicketPriority, { label: string; text: string }> = {
  High: { label: 'High', text: 'text-red-700' },
  Medium: { label: 'Medium', text: 'text-amber-700' },
  Low: { label: 'Low', text: 'text-slate-600' },
}

export const SLA_META: Record<SlaState, Tone> = {
  breached: { label: 'Breached', badge: 'bg-red-50 text-red-800 ring-red-600/25', dot: 'bg-red-500' },
  atRisk: { label: 'At risk', badge: 'bg-amber-50 text-amber-800 ring-amber-600/25', dot: 'bg-amber-500' },
  onTrack: { label: 'On track', badge: 'bg-white text-slate-700 ring-slate-500/25', dot: 'bg-slate-400' },
  met: { label: 'Met', badge: 'bg-emerald-50 text-emerald-800 ring-emerald-600/25', dot: 'bg-emerald-500' },
}

export const CATEGORY_LABELS: Record<TicketCategory, string> = {
  General: 'General',
  Billing: 'Billing',
  Technical: 'Technical',
  Account: 'Account',
  FeatureRequest: 'Feature request',
}

export const SORT_LABELS: Record<SortField, string> = {
  createdAt: 'Created',
  updatedAt: 'Updated',
  priority: 'Priority',
  status: 'Status',
  dueAt: 'SLA due',
}

export function ticketNumber(id: number): string {
  return `#${id}`
}
