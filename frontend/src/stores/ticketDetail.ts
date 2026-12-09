import { defineStore } from 'pinia'
import { computed, reactive, ref } from 'vue'
import { ApiError, asApiError, isAbortError, userMessage, type ApiErrorCode } from '@/api/http'
import { ticketsApi } from '@/api/tickets'
import { describeTeammateChanges, remainingChanges } from '@/lib/conflict'
import { ticketNumber } from '@/lib/ticketMeta'
import type { TicketChanges, TicketDetail } from '@/types/ticket'
import { createLatestRequest, useTicketsStore, type LoadStatus } from './tickets'
import { useToastStore } from './toasts'

interface PendingChange {
  key: number
  changes: TicketChanges
}

export interface ConflictNotice {
  text: string
  /** The rejected change minus whatever the new version already has; null when there is nothing to apply again. */
  retry: TicketChanges | null
}

export type SaveResult ={ ok: true } | { ok: false; error: ApiError }

function failed(status: number, code: ApiErrorCode, message: string): SaveResult {
  return { ok: false, error: new ApiError(status, code, message) }
}

/**
 * The ticket open in the drawer.
 *
 * `confirmed` is the last state the server returned; `ticket` is what the UI shows: `confirmed`
 * with the optimistic change still on the wire laid on top. A ticket has at most one write in
 * flight, so a failed change is rolled back by dropping `pending`.
 */
export const useTicketDetailStore = defineStore('ticketDetail', () => {
  const tickets = useTicketsStore()
  const toasts = useToastStore()

  const ticketId = ref<number | null>(null)
  const confirmed = ref<TicketDetail | null>(null)
  const pending = ref<PendingChange | null>(null)
  const status = ref<LoadStatus>('idle')
  const error = ref<ApiError | null>(null)
  /** Set when a write hit a newer version; editing stays off until the user reloads. */
  const conflict = ref(false)
  /** What the last reload found a teammate had changed, and the rejected inline change that can be applied again. */
  const notice = ref<ConflictNotice | null>(null)
  /** The inline change a conflict rolled back; the edit form keeps its own text, so it is not recorded here. */
  let rejected: TicketChanges | null = null
  const commentDraft = ref('')
  const commentSaving = ref(false)

  const detailRequest = createLatestRequest()
  /** Tickets with a write on the wire. It outlives the drawer: closing does not cancel a save. */
  const writing = reactive(new Set<number>())
  /** Changes every time the drawer opens or closes, so a late response from an earlier opening is dropped. */
  let drawerSession = 0
  let nextKey = 1

  const ticket = computed<TicketDetail | null>(() => {
    if (!confirmed.value) return null
    return pending.value ? applyChanges(confirmed.value, pending.value.changes) : confirmed.value
  })
  const saving = computed(() => ticketId.value !== null && writing.has(ticketId.value))
  /** Property controls, the edit form and the comment composer are off while this is true. */
  const locked = computed(() => saving.value || conflict.value)

  async function open(id: number): Promise<void> {
    if (ticketId.value === id && status.value !== 'error') return
    reset()
    ticketId.value = id
    await fetchDetail(id, { quiet: false })
  }

  /** Quiet fetches keep the current view on screen until the fresh copy arrives. True when it was applied. */
  async function fetchDetail(id: number, { quiet }: { quiet: boolean }): Promise<boolean> {
    const request = detailRequest.start()
    const session = drawerSession
    if (!quiet) status.value = 'loading'
    try {
      const fresh = await ticketsApi.get(id, request.signal)
      if (!request.isCurrent() || session !== drawerSession || ticketId.value !== id) return false
      if (!accept(fresh)) return false
      status.value = 'ready'
      error.value = null
      return true
    } catch (caught) {
      if (isAbortError(caught) || !request.isCurrent()) return false
      if (quiet) {
        toasts.error(userMessage(caught))
      } else {
        error.value = asApiError(caught)
        status.value = 'error'
      }
      return false
    }
  }

  /** Takes a server copy unless the one on screen is already newer. */
  function accept(detail: TicketDetail): boolean {
    if (ticketId.value !== detail.id) return false
    if (confirmed.value && detail.version < confirmed.value.version) return false
    confirmed.value = detail
    syncRow()
    return true
  }

  function close(): void {
    reset()
  }

  function reset(): void {
    drawerSession++
    detailRequest.cancel()
    ticketId.value = null
    confirmed.value = null
    pending.value = null
    error.value = null
    conflict.value = false
    notice.value = null
    rejected = null
    status.value = 'idle'
    commentDraft.value = ''
  }

  /**
   * Shows the server's latest version; the conflict clears only once that copy has loaded. The
   * notice tells what changed meanwhile and offers the rejected inline change again.
   */
  async function reload(): Promise<void> {
    const id = ticketId.value
    const stale = confirmed.value
    if (id === null) return
    pending.value = null
    if (!(await fetchDetail(id, { quiet: true }))) return
    conflict.value = false
    const fresh = confirmed.value
    if (stale && fresh) {
      const retry = rejected ? remainingChanges(rejected, fresh) : null
      notice.value = { text: describeTeammateChanges(stale, fresh) ?? 'A teammate updated this ticket.', retry }
    }
    rejected = null
  }

  function dismissNotice(): void {
    notice.value = null
  }

  /** Puts a ticket on the write lock and joins the list's refetch bookkeeping. */
  function beginWrite(id: number): (changed: boolean) => void {
    writing.add(id)
    const settle = tickets.startWrite()
    return (changed) => {
      writing.delete(id)
      settle(changed)
    }
  }

  /**
   * Saves a change. Optimistic changes show at once and roll back on failure (inline fields);
   * the rest wait for the server and hand validation errors back to the caller (edit form).
   * Only one write per ticket runs at a time, and none while a conflict is unresolved.
   */
  function save(changes: TicketChanges, options: { optimistic: boolean }): Promise<SaveResult> {
    const id = ticketId.value
    const base = confirmed.value
    if (id === null || !base) return Promise.resolve(failed(404, 'TICKET_NOT_FOUND', 'No ticket is open.'))
    if (locked.value) {
      const reason = conflict.value ? 'Reload the ticket before changing it.' : 'Wait for the current save to finish.'
      return Promise.resolve(failed(0, 'UNKNOWN_ERROR', reason))
    }
    const change: PendingChange = { key: nextKey++, changes }
    if (options.optimistic) {
      pending.value = change
      syncRow()
    }
    return send(id, base.version, change, options.optimistic)
  }

  async function send(id: number, version: number, change: PendingChange, optimistic: boolean): Promise<SaveResult> {
    const settle = beginWrite(id)
    // True when the server may now disagree with the list row, including a rolled-back optimistic edit.
    let listStale = false
    try {
      const updated = await ticketsApi.update(id, { version, ...change.changes })
      listStale = true
      dropPending(change)
      if (ticketId.value === id) {
        accept(updated)
        notice.value = null
      } else tickets.syncFromDetail(updated)
      return { ok: true }
    } catch (caught) {
      const failure = asApiError(caught)
      dropPending(change)
      const stillOpen = ticketId.value === id
      if (failure.isConflict) {
        listStale = true
        if (stillOpen) {
          conflict.value = true
          notice.value = null
          rejected = optimistic ? change.changes : null
        } else toasts.error(`${ticketNumber(id)} changed elsewhere, so your edit was not saved.`)
      } else if (optimistic) {
        listStale = true
        toasts.error(`Could not save the change. ${userMessage(failure)}`)
      }
      if (stillOpen) syncRow()
      return { ok: false, error: failure }
    } finally {
      settle(listStale)
    }
  }

  function dropPending(change: PendingChange): void {
    if (pending.value?.key === change.key) pending.value = null
  }

  function syncRow(): void {
    if (ticket.value) tickets.syncFromDetail(ticket.value)
  }

  async function remove(): Promise<boolean> {
    const id = ticketId.value
    const version = confirmed.value?.version
    if (id === null || version === undefined || locked.value) return false
    const settle = beginWrite(id)
    let gone = false
    try {
      await ticketsApi.remove(id, version)
      gone = true
    } catch (caught) {
      const failure = asApiError(caught)
      if (failure.isConflict) {
        if (ticketId.value === id) conflict.value = true
        settle(true)
        return false
      }
      if (failure.code === 'TICKET_NOT_FOUND') {
        gone = true
      } else {
        toasts.error(userMessage(failure))
        settle(false)
        return false
      }
    }
    settle(gone)
    tickets.removeItem(id)
    toasts.success(`Ticket ${ticketNumber(id)} deleted.`)
    return true
  }

  /** Comments leave the ticket version alone, so the detail is refetched to pick up the history entry. */
  async function addComment(body: string): Promise<boolean> {
    const id = ticketId.value
    const text = body.trim()
    if (id === null || !text || locked.value) return false
    const session = drawerSession
    const settle = beginWrite(id)
    commentSaving.value = true
    let posted = false
    try {
      const comment = await ticketsApi.addComment(id, { body: text })
      posted = true
      if (session === drawerSession && confirmed.value) {
        confirmed.value = { ...confirmed.value, comments: [...confirmed.value.comments, comment] }
        commentDraft.value = ''
        toasts.success('Comment posted.')
        syncRow()
        void fetchDetail(id, { quiet: true })
      }
      return true
    } catch (caught) {
      toasts.error(`Could not post the comment. ${userMessage(caught)}`)
      return false
    } finally {
      commentSaving.value = false
      settle(posted)
    }
  }

  return {
    ticketId,
    ticket,
    status,
    error,
    conflict,
    notice,
    saving,
    locked,
    commentDraft,
    commentSaving,
    open,
    close,
    reload,
    dismissNotice,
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
