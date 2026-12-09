import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { asApiError, isAbortError, userMessage, type ApiError } from '@/api/http'
import { ticketsApi } from '@/api/tickets'
import { createDefaultQuery, queryKey } from '@/lib/ticketQuery'
import { PRIORITY_META, STATUS_META, ticketNumber } from '@/lib/ticketMeta'
import type { TicketQuery } from '@/types/query'
import type {
  BulkUpdateRequest,
  CreateTicketRequest,
  TicketDetail,
  TicketOverview,
  TicketPriority,
  TicketStatus,
  TicketSummary,
} from '@/types/ticket'
import { useToastStore } from './toasts'

export type LoadStatus = 'idle' | 'loading' | 'ready' | 'error'

/** One field per bulk action, so the change can be described in a single sentence. */
export type BulkChanges =
  | { status: NonNullable<BulkUpdateRequest['status']> }
  | { priority: NonNullable<BulkUpdateRequest['priority']> }
  | { assignee: string | null }

function describeBulk(count: number, changes: BulkChanges): string {
  const subject = `${count} ${count === 1 ? 'ticket' : 'tickets'}`
  if ('status' in changes) return `${subject} set to ${STATUS_META[changes.status].label}`
  if ('priority' in changes) return `${subject} set to ${PRIORITY_META[changes.priority].label} priority`
  return changes.assignee ? `${subject} assigned to ${changes.assignee}` : `${subject} unassigned`
}

function describeUndo(count: number, changes: BulkChanges): string {
  const subject = `${count} ${count === 1 ? 'ticket' : 'tickets'}`
  const field = 'status' in changes ? 'status' : 'priority' in changes ? 'priority' : 'assignee'
  return `${subject} back to the previous ${field}`
}

function conflictMessage(prefix: string, ids: number[]): string {
  return `${prefix}: ${ids.length ? ids.map(ticketNumber).join(', ') : 'some tickets'} changed since the list loaded.`
}

/** Tickets that held the same value before a bulk change, so one request can put it back. */
export interface UndoGroup {
  changes: BulkChanges
  ids: number[]
}

function bulkValue(ticket: TicketSummary, changes: BulkChanges): string | null {
  if ('status' in changes) return ticket.status
  if ('priority' in changes) return ticket.priority
  return ticket.assignee
}

function restoring(changes: BulkChanges, value: string | null): BulkChanges {
  if ('status' in changes) return { status: value as TicketStatus }
  if ('priority' in changes) return { priority: value as TicketPriority }
  return { assignee: value }
}

/**
 * Groups the updated tickets by the value they had before, since a bulk request sets one value for
 * all its items. Tickets that already held the new value need nothing restored.
 */
export function undoGroups(
  before: readonly TicketSummary[],
  updated: readonly TicketSummary[],
  changes: BulkChanges,
): UndoGroup[] {
  const previous = new Map(before.map((ticket) => [ticket.id, ticket]))
  const groups = new Map<string | null, UndoGroup>()
  for (const ticket of updated) {
    const old = previous.get(ticket.id)
    if (!old) continue
    const oldValue = bulkValue(old, changes)
    if (oldValue === bulkValue(ticket, changes)) continue
    const group = groups.get(oldValue) ?? { changes: restoring(changes, oldValue), ids: [] }
    group.ids.push(ticket.id)
    groups.set(oldValue, group)
  }
  return [...groups.values()]
}

// Writes that land close together share one refetch.
const REFETCH_DELAY_MS = 250

/**
 * Starts requests that supersede each other: a new one aborts the previous, and a response that
 * still slips through (already parsed when the abort landed) is recognised by its generation.
 */
export function createLatestRequest() {
  let generation = 0
  let controller: AbortController | null = null

  return {
    start() {
      controller?.abort()
      controller = new AbortController()
      const mine = ++generation
      return { signal: controller.signal, isCurrent: () => mine === generation }
    },
    cancel() {
      controller?.abort()
      controller = null
      generation++
    },
  }
}

/**
 * Server state for the list. The route owns the query: the view feeds every route change into
 * `setQuery`, so components never write list state directly. The server decides which tickets
 * belong on the page, so every write ends with a refetch of the list and the overview.
 */
export const useTicketsStore = defineStore('tickets', () => {
  const toasts = useToastStore()

  const query = ref<TicketQuery>(createDefaultQuery())
  const items = ref<TicketSummary[]>([])
  const total = ref(0)
  const status = ref<LoadStatus>('idle')
  const error = ref<ApiError | null>(null)
  const selectedIds = ref(new Set<number>())
  const bulkSaving = ref(false)
  const overview = ref<TicketOverview | null>(null)
  /** The last overview request: an error with numbers on screen means they are stale, not missing. */
  const overviewStatus = ref<LoadStatus>('idle')
  /** When the overview last loaded, as epoch milliseconds. */
  const refreshedAt = ref<number | null>(null)
  const writesInFlight = ref(0)
  const refreshHolds = ref(0)

  let listIsStale = false
  let refetchTimer: ReturnType<typeof setTimeout> | undefined

  const listRequest = createLatestRequest()
  const overviewRequest = createLatestRequest()

  const pageCount = computed(() => Math.max(1, Math.ceil(total.value / query.value.pageSize)))
  const selectedCount = computed(() => selectedIds.value.size)

  async function setQuery(next: TicketQuery): Promise<void> {
    const unchanged = queryKey(next) === queryKey(query.value)
    if (unchanged && (status.value === 'ready' || status.value === 'loading')) return
    query.value = next
    if (!unchanged) selectedIds.value = new Set()
    await load()
  }

  /** A quiet load keeps the rows on screen and stays silent when it fails. */
  async function load({ quiet = false }: { quiet?: boolean } = {}): Promise<void> {
    const request = listRequest.start()
    if (!quiet) {
      status.value = 'loading'
      error.value = null
    }
    try {
      const page = await ticketsApi.list(query.value, request.signal)
      if (!request.isCurrent()) return
      items.value = page.items
      total.value = page.total
      status.value = 'ready'
      error.value = null
      const visible = new Set(page.items.map((ticket) => ticket.id))
      selectedIds.value = new Set([...selectedIds.value].filter((id) => visible.has(id)))
    } catch (caught) {
      if (isAbortError(caught) || !request.isCurrent()) return
      // A quiet load may have replaced the one that was showing the skeleton, so it must not leave it spinning.
      if (quiet && status.value !== 'loading') return
      error.value = asApiError(caught)
      status.value = 'error'
    }
  }

  async function loadOverview(): Promise<void> {
    const request = overviewRequest.start()
    overviewStatus.value = 'loading'
    try {
      const fresh = await ticketsApi.overview(request.signal)
      if (!request.isCurrent()) return
      overview.value = fresh
      overviewStatus.value = 'ready'
      refreshedAt.value = Date.now()
    } catch (caught) {
      if (isAbortError(caught) || !request.isCurrent()) return
      // The band keeps its last known numbers; without any it offers a retry.
      overviewStatus.value = 'error'
    }
  }

  function refresh({ quiet = false }: { quiet?: boolean } = {}): Promise<void[]> {
    return Promise.all([load({ quiet }), loadOverview()])
  }

  /**
   * Marks a write as in flight. Call the returned function when it settles, saying whether the
   * server may now disagree with the list; once the last pending write settles, one refetch follows.
   */
  function startWrite(): (changed: boolean) => void {
    writesInFlight.value++
    clearTimeout(refetchTimer)
    refetchTimer = undefined
    let settled = false
    return (changed) => {
      if (settled) return
      settled = true
      writesInFlight.value--
      if (changed) listIsStale = true
      if (writesInFlight.value === 0 && listIsStale) scheduleRefetch()
    }
  }

  function scheduleRefetch(): void {
    clearTimeout(refetchTimer)
    refetchTimer = setTimeout(() => {
      refetchTimer = undefined
      listIsStale = false
      void refresh({ quiet: true })
    }, REFETCH_DELAY_MS)
  }

  /** Dialogs and dirty forms hold the periodic refresh; the returned function releases the hold. */
  function holdRefresh(): () => void {
    refreshHolds.value++
    let released = false
    return () => {
      if (released) return
      released = true
      refreshHolds.value--
    }
  }

  /** The periodic refresh: skipped in a hidden tab, during a write or while something is being edited. */
  async function refreshIfIdle(): Promise<void> {
    if (document.visibilityState !== 'visible') return
    if (status.value === 'idle' || status.value === 'loading') return
    if (writesInFlight.value > 0 || refreshHolds.value > 0 || refetchTimer !== undefined) return
    await refresh({ quiet: true })
  }

  function cancelRequests(): void {
    clearTimeout(refetchTimer)
    refetchTimer = undefined
    listIsStale = false
    listRequest.cancel()
    overviewRequest.cancel()
  }

  function replaceRows(summaries: TicketSummary[]): void {
    const byId = new Map(summaries.map((summary) => [summary.id, summary]))
    items.value = items.value.map((row) => byId.get(row.id) ?? row)
  }

  /** Mirrors a ticket edited in the drawer into its row at once; the refetch that follows has the final say. */
  function syncFromDetail(detail: TicketDetail): void {
    const { description: _description, comments, history: _history, ...fields } = detail
    replaceRows([{ ...fields, commentCount: comments.length }])
  }

  function removeItem(id: number): void {
    const before = items.value.length
    items.value = items.value.filter((ticket) => ticket.id !== id)
    if (items.value.length < before) total.value = Math.max(0, total.value - 1)
    if (selectedIds.value.has(id)) {
      selectedIds.value = new Set([...selectedIds.value].filter((selected) => selected !== id))
    }
  }

  function toggleSelected(id: number): void {
    const next = new Set(selectedIds.value)
    if (!next.delete(id)) next.add(id)
    selectedIds.value = next
  }

  function setPageSelected(selected: boolean): void {
    selectedIds.value = selected ? new Set(items.value.map((ticket) => ticket.id)) : new Set()
  }

  function clearSelection(): void {
    selectedIds.value = new Set()
  }

  /**
   * Sends the versions the user is looking at; the API applies the batch all or nothing, so a
   * conflict means nothing changed and the refetch shows what did.
   */
  async function bulkUpdate(changes: BulkChanges): Promise<boolean> {
    const selected = items.value.filter((ticket) => selectedIds.value.has(ticket.id))
    if (selected.length === 0 || bulkSaving.value) return false
    bulkSaving.value = true
    const settle = startWrite()
    let changed = false
    try {
      const { updated } = await ticketsApi.bulkUpdate({
        items: selected.map(({ id, version }) => ({ id, version })),
        ...changes,
      })
      changed = true
      replaceRows(updated)
      const groups = undoGroups(selected, updated, changes)
      const versions = new Map(updated.map(({ id, version }) => [id, version]))
      toasts.success(
        `${describeBulk(updated.length, changes)}.`,
        groups.length ? { action: { label: 'Undo', run: () => void undoBulk(groups, versions, changes) } } : undefined,
      )
      return true
    } catch (caught) {
      const failure = asApiError(caught)
      if (failure.isConflict) {
        changed = true
        toasts.error(`${conflictMessage('Nothing was changed', failure.conflictIds)} Review and try again.`)
      } else {
        toasts.error(userMessage(failure))
      }
      return false
    } finally {
      bulkSaving.value = false
      settle(changed)
    }
  }

  /**
   * Puts the previous values back, one bulk request per value. The versions are the ones the
   * change returned, so a ticket someone touched in between answers 409 and is left alone.
   */
  async function undoBulk(groups: UndoGroup[], versions: ReadonlyMap<number, number>, original: BulkChanges): Promise<boolean> {
    if (bulkSaving.value) {
      toasts.error('Another bulk change is still running. Try undoing again in a moment.')
      return false
    }
    bulkSaving.value = true
    const settle = startWrite()
    const total = groups.reduce((sum, group) => sum + group.ids.length, 0)
    let restored = 0
    let changed = false
    try {
      for (const group of groups) {
        const { updated } = await ticketsApi.bulkUpdate({
          items: group.ids.map((id) => ({ id, version: versions.get(id) ?? 0 })),
          ...group.changes,
        })
        changed = true
        restored += updated.length
        replaceRows(updated)
      }
      // The API only ever shortens a deadline when priority rises, so undoing that cannot lengthen it again.
      const note = 'priority' in original ? ' SLA deadlines that were shortened stay as they are.' : ''
      toasts.success(`Undone: ${describeUndo(restored, original)}.${note}`)
      return true
    } catch (caught) {
      const failure = asApiError(caught)
      const done = restored > 0 ? ` ${restored} of ${total} tickets were restored.` : ' Nothing was restored.'
      if (failure.isConflict) {
        changed = true
        toasts.error(`${conflictMessage('Could not undo', failure.conflictIds)}${done}`)
      } else {
        toasts.error(`Could not undo. ${userMessage(failure)}${done}`)
      }
      return false
    } finally {
      bulkSaving.value = false
      settle(changed)
    }
  }

  /** Deletes the version shown in the row; a conflict deletes nothing and the refetch shows what changed. */
  async function remove(ticket: Pick<TicketSummary, 'id' | 'version'>): Promise<boolean> {
    const settle = startWrite()
    let changed = false
    try {
      await ticketsApi.remove(ticket.id, ticket.version)
      changed = true
    } catch (caught) {
      const failure = asApiError(caught)
      if (failure.isConflict) {
        changed = true
        toasts.error(`Ticket ${ticketNumber(ticket.id)} changed since the list loaded. Nothing was deleted.`)
        return false
      }
      // Someone else deleted it first: the outcome the user asked for.
      if (failure.code !== 'TICKET_NOT_FOUND') {
        toasts.error(userMessage(failure))
        return false
      }
      changed = true
    } finally {
      settle(changed)
    }
    removeItem(ticket.id)
    toasts.success(`Ticket ${ticketNumber(ticket.id)} deleted.`)
    return true
  }

  async function create(
    request: CreateTicketRequest,
  ): Promise<{ ok: true; ticket: TicketDetail } | { ok: false; error: ApiError }> {
    const settle = startWrite()
    let created = false
    try {
      const ticket = await ticketsApi.create(request)
      created = true
      toasts.success(`Ticket ${ticketNumber(ticket.id)} created.`)
      return { ok: true, ticket }
    } catch (caught) {
      return { ok: false, error: asApiError(caught) }
    } finally {
      settle(created)
    }
  }

  return {
    query,
    items,
    total,
    status,
    error,
    selectedIds,
    bulkSaving,
    overview,
    overviewStatus,
    refreshedAt,
    writesInFlight,
    pageCount,
    selectedCount,
    setQuery,
    load,
    loadOverview,
    refresh,
    refreshIfIdle,
    startWrite,
    holdRefresh,
    cancelRequests,
    syncFromDetail,
    removeItem,
    toggleSelected,
    setPageSelected,
    clearSelection,
    bulkUpdate,
    undoBulk,
    remove,
    create,
  }
})
