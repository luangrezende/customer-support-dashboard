import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { ApiError, asApiError, isAbortError, userMessage } from '@/api/http'
import { ticketsApi } from '@/api/tickets'
import type { TicketChanges, TicketDetail } from '@/types/ticket'
import type { LoadStatus } from './tickets'
import { useSessionStore } from './session'
import { useTicketsStore } from './tickets'
import { useToastStore } from './toasts'

export const CONFLICT_MESSAGE = 'Someone else changed this ticket. Showing the latest version.'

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
 * just dropping it from `pending`, which also keeps later successful changes intact.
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
  const savingCount = ref(0)
  const commentDraft = ref('')
  const commentSaving = ref(false)

  let loading: AbortController | null = null
  let nextKey = 1
  // Saves run one at a time so each PATCH carries the version returned by the previous one.
  let saveQueue: Promise<unknown> = Promise.resolve()
  // Bumped on a conflict so saves queued behind it, built on stale data, are dropped.
  let generation = 0

  const ticket = computed<TicketDetail | null>(() => {
    if (!confirmed.value) return null
    return pending.value.reduce<TicketDetail>((shown, change) => applyChanges(shown, change.changes), confirmed.value)
  })
  const saving = computed(() => savingCount.value > 0)

  async function open(id: number): Promise<void> {
    if (ticketId.value === id && status.value !== 'error') return
    reset()
    ticketId.value = id
    status.value = 'loading'
    const controller = new AbortController()
    loading = controller
    try {
      confirmed.value = await ticketsApi.get(id, controller.signal)
      status.value = 'ready'
    } catch (caught) {
      if (isAbortError(caught)) return
      error.value = asApiError(caught)
      status.value = 'error'
    } finally {
      if (loading === controller) loading = null
    }
  }

  function close(): void {
    reset()
  }

  function reset(): void {
    loading?.abort()
    loading = null
    ticketId.value = null
    confirmed.value = null
    pending.value = []
    error.value = null
    status.value = 'idle'
    commentDraft.value = ''
  }

  /** Refetches quietly, keeping the current view on screen until the fresh copy arrives. */
  async function refresh(): Promise<void> {
    const id = ticketId.value
    if (id === null) return
    try {
      const fresh = await ticketsApi.get(id)
      // A save that finished meanwhile may already hold a newer version than this read.
      if (ticketId.value === id && (!confirmed.value || fresh.version >= confirmed.value.version)) {
        confirmed.value = fresh
        tickets.syncFromDetail(fresh)
      }
    } catch (caught) {
      toasts.error(userMessage(caught))
    }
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
    const queuedIn = generation
    const result = saveQueue.then(() => send(id, change, queuedIn, options.optimistic))
    saveQueue = result
    return result
  }

  async function send(id: number, change: PendingChange, queuedIn: number, optimistic: boolean): Promise<SaveResult> {
    const version = queuedIn === generation ? versionOf(id) : undefined
    if (version === undefined) {
      drop(change)
      return { ok: false, error: new ApiError(409, 'TICKET_VERSION_CONFLICT', CONFLICT_MESSAGE) }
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
      if (failure.code === 'TICKET_VERSION_CONFLICT') {
        toasts.info(CONFLICT_MESSAGE)
        if (stillOpen) {
          generation++
          pending.value = []
          await refresh()
        }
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
    if (id === null) return false
    try {
      await ticketsApi.remove(id)
    } catch (caught) {
      if (asApiError(caught).code !== 'TICKET_NOT_FOUND') {
        toasts.error(userMessage(caught))
        return false
      }
    }
    tickets.removeItem(id)
    void tickets.loadOverview()
    toasts.success(`Ticket #${id} deleted.`)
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
        // Picks up the history entry, timestamps and version the server wrote alongside the comment.
        void refresh()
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
    saving,
    commentDraft,
    commentSaving,
    open,
    close,
    refresh,
    save,
    remove,
    addComment,
  }
})

function applyChanges(ticket: TicketDetail, changes: TicketChanges): TicketDetail {
  const { assignee, customerName, customerEmail, ...rest } = changes
  const next: TicketDetail = { ...ticket, ...rest }
  if (assignee !== undefined) next.assignee = assignee || null
  if (customerName !== undefined) next.customerName = customerName || null
  if (customerEmail !== undefined) next.customerEmail = customerEmail || null
  return next
}
