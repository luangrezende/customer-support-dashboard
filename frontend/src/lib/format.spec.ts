import { describe, expect, it } from 'vitest'
import { describeSla, formatDay, formatDuration, formatRelativeTime, slaStateAt } from './format'

const NOW = Date.parse('2026-03-10T12:00:00Z')
const minutes = (n: number) => n * 60_000
const hours = (n: number) => n * 3_600_000
const iso = (offsetMs: number) => new Date(NOW + offsetMs).toISOString()

describe('formatDuration', () => {
  it.each([
    [minutes(0.2), '1 min'],
    [minutes(5), '5 min'],
    [minutes(59.9), '59 min'],
    [hours(3.9), '3h'],
    [hours(47), '47h'],
    [hours(73), '3d'],
    [-hours(2), '2h'],
  ])('formats %d ms as %s', (ms, expected) => {
    expect(formatDuration(ms)).toBe(expected)
  })
})

describe('formatRelativeTime', () => {
  it('says just now for the last few seconds', () => {
    expect(formatRelativeTime(iso(-10_000), NOW)).toBe('just now')
  })

  it('uses compact units within a week', () => {
    expect(formatRelativeTime(iso(-minutes(5)), NOW)).toBe('5 min ago')
    expect(formatRelativeTime(iso(-hours(30)), NOW)).toBe('30h ago')
    expect(formatRelativeTime(iso(-hours(24 * 6)), NOW)).toBe('6d ago')
  })

  it('switches to a calendar date after a week', () => {
    expect(formatRelativeTime('2026-02-14T12:00:00Z', NOW)).toBe('Feb 14')
    expect(formatRelativeTime('2025-12-24T12:00:00Z', NOW)).toBe('Dec 24, 2025')
  })
})

describe('slaStateAt', () => {
  const eightHourTicket = (dueOffset: number, resolvedOffset: number | null = null) => ({
    createdAt: iso(dueOffset - hours(8)),
    dueAt: iso(dueOffset),
    resolvedAt: resolvedOffset === null ? null : iso(resolvedOffset),
  })

  it('is on track with more than a quarter of the window left', () => {
    expect(slaStateAt(eightHourTicket(hours(3)), NOW)).toBe('onTrack')
  })

  it('is at risk inside the last quarter of the window', () => {
    expect(slaStateAt(eightHourTicket(hours(2)), NOW)).toBe('atRisk')
  })

  it('is breached once the deadline passes without a resolution', () => {
    expect(slaStateAt(eightHourTicket(-minutes(1)), NOW)).toBe('breached')
  })

  it('judges resolved tickets by their resolution time, not by now', () => {
    expect(slaStateAt(eightHourTicket(-hours(5), -hours(6)), NOW)).toBe('met')
    expect(slaStateAt(eightHourTicket(-hours(5), -hours(4)), NOW)).toBe('breached')
  })
})

describe('describeSla', () => {
  it('shows the time left or overdue for open tickets', () => {
    expect(describeSla({ createdAt: iso(-hours(1)), dueAt: iso(hours(23)), resolvedAt: null }, NOW)).toEqual({
      state: 'onTrack',
      label: 'in 23h',
    })
    expect(describeSla({ createdAt: iso(-hours(10)), dueAt: iso(-hours(2)), resolvedAt: null }, NOW)).toEqual({
      state: 'breached',
      label: '2h overdue',
    })
  })

  it('shows the outcome for resolved tickets', () => {
    const base = { createdAt: iso(-hours(30)), dueAt: iso(-hours(6)) }
    expect(describeSla({ ...base, resolvedAt: iso(-hours(10)) }, NOW).label).toBe('Met')
    expect(describeSla({ ...base, resolvedAt: iso(-hours(1)) }, NOW).label).toBe('Missed')
  })
})

describe('formatDay', () => {
  it('keeps the calendar day regardless of the local time zone', () => {
    expect(formatDay('2026-12-08')).toBe('Dec 8')
  })
})
