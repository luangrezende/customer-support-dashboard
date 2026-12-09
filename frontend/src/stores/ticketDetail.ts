import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { ApiError, asApiError, isAbortError, userMessage } from '@/api/http'
import { ticketsApi } from '@/api/tickets'
import { ticketNumber } from '@/lib/ticketMeta'
import type { TicketChanges, TicketDetail } from '@/types/ticket'
import { useSessionStore } from './session'
import { createLatestRequest, useTicketsStore, type LoadStatus } from './tickets'
import { useToastStore } from './toasts'

interface PendingChange {
  key: number
  changes: TicketChanges
}

export type SaveResult = { ok: true } | { ok: false; error: ApiError }

/**
 * The ticket open in the drawer.
 *
 * `confirmed` is the last state the server returned; `ticket` is what the UI shows: `confirmed`
 * with the optimistic changes still on the wire laid on top. Rolling back a failed change is then
 * just dropping it from `pending`, which keeps later successful changes intact.
 */
export const useTicketDetailStore = defineStore('ticketDetail', () => {
  const tickets = useTicketsStore()
  const toasts = useToastStore()
  const session = useSessionStore()

  const ticketId = ref<number | null>(null)
  const confirmed = ref<TicketDetail | null>(null)
  const pending = ref<PendingChange[]>([])
  const status = ref<LoadStatus>('idle')
  const error = ref<ApiError | null>(null)
  /** Set when a save hit a newer version; the user decides when to reload. */
  const conflict = ref(false)
  const savingCount = ref(0)
  const commentDraft = ref('')
  const commentSaving = ref(false)

  const detailRequest = createLatestRequest()
  // One chain per ticket: each save waits for the previous one and sends the version it returned.
  const queues = new Map<number, Promise<unknown>>()
  let nextKey = 1

  const ticket = computed<TicketDetail | null>(() => {
    if (!confirmed.value) return null
    return pending.value.reduce<TicketDetail>((shown, change) => applyChanges(shown, change.changes), confirmed.value)
  })
  const saving = computed(() => savingCount.value > 0)

  async function open(id: number): Promise<void> {
    if (ticketId.value === id && status.value !== 'error') return
    reset()
    ticketId.value = id
    await fetchDetail(id, { quiet: false })
  }

  /** Quiet fetches keep the current view on screen until the fresh copy arrives. */
  async function fetchDetail(id: number, { quiet }: { quiet: boolean }): Promise<void> {
    const request = detailRequest.start()
    if (!quiet) status.value = 'loading'
    try {
      const fresh = await ticketsApi.get(id, request.signal)
      if (!request.isCurrent() || ticketId.value !== id) return
      confirmed.value = fresh
      status.value = 'ready'
      error.value = null
      tickets.syncFromDetail(fresh)
    } catch (caught) {
      if (isAbortError(caught) || !request.isCurrent()) return
      if (quiet) {
        toasts.error(userMessage(caught))
      } else {
        error.value = asApiError(caught)
        status.value = 'error'
      }
    }
  }

  function close(): void {
    reset()
  }

  function reset(): void {
    detailRequest.cancel()
    ticketId.value = null
    confirmed.value = null
    pending.value = []
    error.value = null
    conflict.value = false
    status.value = 'idle'
    commentDraft.value = ''
  }

  /** Discards unsaved optimistic state and shows the server's latest version. */
  async function reload(): Promise<void> {
    if (ticketId.value === null) return
    pending.value = []
    conflict.value = false
    await fetchDetail(ticketId.value, { quiet: true })
  }

  /**
   * Saves a change. Optimistic changes show at once and roll back on failure (inline fields);
   * the rest wait for the server and hand validation errors back to the caller (edit form).
   */
  function save(changes: TicketChanges, options: { optimistic: boolean }): Promise<SaveResult> {
    const id = ticketId.value
    if (id === null || !confirmed.value) {
      return Promise.resolve({ ok: false, error: new ApiError(404, 'TICKET_NOT_FOUND', 'No ticket is open.') })
    }
    const change: PendingChange = { key: nextKey++, changes }
    if (options.optimistic) {
      pending.value = [...pending.value, change]
      syncRow()
    }
    const previous = queues.get(id) ?? Promise.resolve()
    const result = previous.then(() => send(id, change, options.optimistic))
    queues.set(id, result)
    void result.then(() => {
      if (queues.get(id) === result) queues.delete(id)
    })
    return result
  }

  async function send(id: number, change: PendingChange, optimistic: boolean): Promise<SaveResult> {
    const version = versionOf(id)
    if (version === undefined) {
      drop(change)
      return { ok: false, error: new ApiError(404, 'TICKET_NOT_FOUND', 'The ticket is no longer loaded.') }
    }
    savingCount.value++
    try {
      const updated = await ticketsApi.update(id, { version, ...change.changes })
      if (ticketId.value === id) confirmed.value = updated
      drop(change)
      tickets.syncFromDetail(updated)
      return { ok: true }
    } catch (caught) {
      const failure = asApiError(caught)
      drop(change)
      const stillOpen = ticketId.value === id
      if (failure.isConflict && stillOpen) {
        conflict.value = true
      } else if (failure.isConflict) {
        toasts.error(`${ticketNumber(id)} changed elsewhere, so your edit was not saved.`)
      } else if (optimistic) {
        toasts.error(`Could not save the change. ${userMessage(failure)}`)
      }
      if (stillOpen) syncRow()
      else void tickets.load()
      return { ok: false, error: failure }
    } finally {
      savingCount.value--
    }
  }

  /** The drawer may have moved on by the time a queued save runs; the list row still knows the version. */
  function versionOf(id: number): number | undefined {
    if (confirmed.value?.id === id) return confirmed.value.version
    return tickets.items.find((row) => row.id === id)?.version
  }

  function drop(change: PendingChange): void {
    pending.value = pending.value.filter((candidate) => candidate.key !== change.key)
  }

  function syncRow(): void {
    if (ticket.value) tickets.syncFromDetail(ticket.value)
  }

  async function remove(): Promise<boolean> {
    const id = ticketId.value
    const version = confirmed.value?.version
    if (id === null || version === undefined) return false
    try {
      await ticketsApi.remove(id, version)
    } catch (caught) {
      const failure = asApiError(caught)
      if (failure.isConflict) {
        conflict.value = true
        return false
      }
      if (failure.code !== 'TICKET_NOT_FOUND') {
        toasts.error(userMessage(failure))
        return false
      }
    }
    tickets.removeItem(id)
    void tickets.loadOverview()
    toasts.success(`Ticket ${ticketNumber(id)} deleted.`)
    return true
  }

  async function addComment(body: string): Promise<boolean> {
    const id = ticketId.value
    const text = body.trim()
    if (id === null || !text || commentSaving.value) return false
    commentSaving.value = true
    try {
      const comment = await ticketsApi.addComment(id, { author: session.currentUser, body: text })
      if (ticketId.value === id && confirmed.value) {
        confirmed.value = { ...confirmed.value, comments: [...confirmed.value.comments, comment] }
        commentDraft.value = ''
        syncRow()
        // Picks up the history entry and timestamps the server wrote alongside the comment.
        if (pending.value.length === 0) void fetchDetail(id, { quiet: true })
      }
      return true
    } catch (caught) {
      toasts.error(`Could not post the comment. ${userMessage(caught)}`)
      return false
    } finally {
      commentSaving.value = false
    }
  }

  return {
    ticketId,
    ticket,
    status,
    error,
    conflict,
    saving,
    commentDraft,
    commentSaving,
    open,
    close,
    reload,
    save,
    remove,
    addComment,
  }
})

function applyChanges(ticket: TicketDetail, changes: TicketChanges): TicketDetail {
  const { customerName, customerEmail, ...rest } = changes
  const next: TicketDetail = { ...ticket, ...rest }
  if (customerName !== undefined) next.customerName = customerName || null
  if (customerEmail !== undefined) next.customerEmail = customerEmail || null
  return next
}
