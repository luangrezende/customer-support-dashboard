import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { asApiError, isAbortError, userMessage, type ApiError } from '@/api/http'
import { ticketsApi } from '@/api/tickets'
import { createDefaultQuery, queryKey } from '@/lib/ticketQuery'
import { ticketNumber } from '@/lib/ticketMeta'
import type { TicketQuery } from '@/types/query'
import type {
  BulkUpdateRequest,
  CreateTicketRequest,
  TicketDetail,
  TicketOverview,
  TicketSummary,
} from '@/types/ticket'
import { useToastStore } from './toasts'

export type LoadStatus = 'idle' | 'loading' | 'ready' | 'error'

export type BulkChanges = Omit<BulkUpdateRequest, 'items'>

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
 * `setQuery`, so components never write list state directly.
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

  async function load(): Promise<void> {
    const request = listRequest.start()
    status.value = 'loading'
    error.value = null
    try {
      const page = await ticketsApi.list(query.value, request.signal)
      if (!request.isCurrent()) return
      items.value = page.items
      total.value = page.total
      status.value = 'ready'
      const visible = new Set(page.items.map((ticket) => ticket.id))
      selectedIds.value = new Set([...selectedIds.value].filter((id) => visible.has(id)))
    } catch (caught) {
      if (isAbortError(caught) || !request.isCurrent()) return
      error.value = asApiError(caught)
      status.value = 'error'
    }
  }

  async function loadOverview(): Promise<void> {
    const request = overviewRequest.start()
    try {
      const fresh = await ticketsApi.overview(request.signal)
      if (request.isCurrent()) overview.value = fresh
    } catch {
      // The strip keeps its last known numbers; the list surfaces connectivity problems.
    }
  }

  function refresh(): Promise<void[]> {
    return Promise.all([load(), loadOverview()])
  }

  function cancelRequests(): void {
    listRequest.cancel()
    overviewRequest.cancel()
  }

  function replaceRows(summaries: TicketSummary[]): void {
    const byId = new Map(summaries.map((summary) => [summary.id, summary]))
    items.value = items.value.map((row) => byId.get(row.id) ?? row)
  }

  /** Mirrors a ticket edited in the drawer into its row, without refetching the page. */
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
   * conflict means nothing changed and the page is refetched to show what did.
   */
  async function bulkUpdate(changes: BulkChanges): Promise<boolean> {
    const selected = items.value.filter((ticket) => selectedIds.value.has(ticket.id))
    if (selected.length === 0 || bulkSaving.value) return false
    bulkSaving.value = true
    try {
      const { updated } = await ticketsApi.bulkUpdate({
        items: selected.map(({ id, version }) => ({ id, version })),
        ...changes,
      })
      replaceRows(updated)
      toasts.success(`Updated ${updated.length} ${updated.length === 1 ? 'ticket' : 'tickets'}.`)
      void loadOverview()
      return true
    } catch (caught) {
      const failure = asApiError(caught)
      if (failure.isConflict) {
        const ids = failure.conflictIds.map(ticketNumber).join(', ')
        toasts.error(`Nothing was changed: ${ids || 'some tickets'} changed since the list loaded. Review and try again.`)
        void refresh()
      } else {
        toasts.error(userMessage(failure))
      }
      return false
    } finally {
      bulkSaving.value = false
    }
  }

  async function create(
    request: CreateTicketRequest,
  ): Promise<{ ok: true; ticket: TicketDetail } | { ok: false; error: ApiError }> {
    try {
      const ticket = await ticketsApi.create(request)
      toasts.success(`Ticket ${ticketNumber(ticket.id)} created.`)
      void refresh()
      return { ok: true, ticket }
    } catch (caught) {
      return { ok: false, error: asApiError(caught) }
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
    pageCount,
    selectedCount,
    setQuery,
    load,
    loadOverview,
    refresh,
    cancelRequests,
    syncFromDetail,
    removeItem,
    toggleSelected,
    setPageSelected,
    clearSelection,
    bulkUpdate,
    create,
  }
})
