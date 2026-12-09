import type { SortField } from '@/types/query'
import type { SlaState, TicketCategory, TicketPriority, TicketStatus } from '@/types/ticket'

/** Display tones, mapped to colours by the badge components so this module stays free of class strings. */
export type MetaTone = 'muted' | 'accent' | 'ok' | 'faint' | 'risk' | 'breach'

export const STATUS_META: Record<TicketStatus, { label: string; tone: MetaTone }> = {
  Open: { label: 'Open', tone: 'muted' },
  InProgress: { label: 'In progress', tone: 'accent' },
  Resolved: { label: 'Resolved', tone: 'ok' },
  Closed: { label: 'Closed', tone: 'faint' },
}

export const PRIORITY_META: Record<TicketPriority, { label: string; level: 1 | 2 | 3 }> = {
  High: { label: 'High', level: 3 },
  Medium: { label: 'Medium', level: 2 },
  Low: { label: 'Low', level: 1 },
}

export const SLA_META: Record<SlaState, { label: string; tone: MetaTone }> = {
  breached: { label: 'Breached', tone: 'breach' },
  atRisk: { label: 'At risk', tone: 'risk' },
  onTrack: { label: 'On track', tone: 'muted' },
  met: { label: 'Met', tone: 'ok' },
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
