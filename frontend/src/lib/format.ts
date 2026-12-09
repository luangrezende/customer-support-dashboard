import type { SlaState } from '@/types/ticket'

const MINUTE = 60_000
const HOUR = 60 * MINUTE
const DAY = 24 * HOUR
const JUST_NOW = 45_000
const AT_RISK_SHARE = 0.25

const shortDate = new Intl.DateTimeFormat('en-US', { month: 'short', day: 'numeric' })
const shortDateWithYear = new Intl.DateTimeFormat('en-US', { month: 'short', day: 'numeric', year: 'numeric' })
const utcDayFormat = new Intl.DateTimeFormat('en-US', { month: 'short', day: 'numeric', timeZone: 'UTC' })
const dateTime = new Intl.DateTimeFormat('en-US', { dateStyle: 'medium', timeStyle: 'short' })

/** Compact, rounded-down duration: deadlines should never look further away than they are. */
export function formatDuration(ms: number): string {
  const abs = Math.abs(ms)
  if (abs < HOUR) return `${Math.max(1, Math.floor(abs / MINUTE))} min`
  if (abs < 2 * DAY) return `${Math.floor(abs / HOUR)}h`
  return `${Math.floor(abs / DAY)}d`
}

export function formatRelativeTime(iso: string, now: number): string {
  const elapsed = now - Date.parse(iso)
  if (elapsed < JUST_NOW) return 'just now'
  if (elapsed < 7 * DAY) return `${formatDuration(elapsed)} ago`
  const date = new Date(iso)
  return date.getFullYear() === new Date(now).getFullYear() ? shortDate.format(date) : shortDateWithYear.format(date)
}

export function formatDateTime(iso: string): string {
  return dateTime.format(new Date(iso))
}

/** Formats a YYYY-MM-DD filter day as written, without shifting it into the local time zone. */
export function formatDay(day: string): string {
  return utcDayFormat.format(new Date(`${day}T00:00:00Z`))
}

interface SlaClock {
  createdAt: string
  dueAt: string
  resolvedAt: string | null
}

/**
 * Same rule the API applies, evaluated against a ticking clock so a ticket that crosses its
 * deadline while on screen changes state without waiting for a refetch.
 */
export function slaStateAt(ticket: SlaClock, now: number): SlaState {
  const due = Date.parse(ticket.dueAt)
  if (ticket.resolvedAt) return Date.parse(ticket.resolvedAt) <= due ? 'met' : 'breached'
  if (now > due) return 'breached'
  const target = due - Date.parse(ticket.createdAt)
  return due - now <= target * AT_RISK_SHARE ? 'atRisk' : 'onTrack'
}

export interface SlaDisplay {
  state: SlaState
  label: string
}

export function describeSla(ticket: SlaClock, now: number): SlaDisplay {
  const state = slaStateAt(ticket, now)
  if (ticket.resolvedAt) return { state, label: state === 'met' ? 'Met' : 'Missed' }
  const remaining = Date.parse(ticket.dueAt) - now
  return { state, label: remaining < 0 ? `${formatDuration(remaining)} overdue` : `in ${formatDuration(remaining)}` }
}
