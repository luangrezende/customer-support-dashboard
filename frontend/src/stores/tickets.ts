import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { asApiError, isAbortError, userMessage, type ApiError } from '@/api/http'
import { ticketsApi } from '@/api/tickets'
import { createDefaultQuery, queryKey } from '@/lib/ticketQuery'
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

export type BulkChanges = Omit<BulkUpdateRequest, 'ids'>

/**
 * The ticket list for the current URL query. The route is the source of truth for `query`:
 * the view feeds every route change into `setQuery`, and components never write it directly.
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

  let inFlight: AbortController | null = null

  const pageCount = computed(() => Math.max(1, Math.ceil(total.value / query.value.pageSize)))
  const selectedCount = computed(() => selectedIds.value.size)
  const allOnPageSelected = computed(
    () => items.value.length > 0 && items.value.every((ticket) => selectedIds.value.has(ticket.id)),
  )

  async function setQuery(next: TicketQuery): Promise<void> {
    const unchanged = queryKey(next) === queryKey(query.value)
    if (unchanged && (status.value === 'ready' || status.value === 'loading')) return
    query.value = next
    if (!unchanged) selectedIds.value = new Set()
    await load()
  }

  /** Last request wins: a newer query aborts the one still on the wire. */
  async function load(): Promise<void> {
    inFlight?.abort()
    const controller = new AbortController()
    inFlight = controller
    status.value = 'loading'
    error.value = null
    try {
      const page = await ticketsApi.list(query.value, controller.signal)
      items.value = page.items
      total.value = page.total
      status.value = 'ready'
      const visible = new Set(page.items.map((ticket) => ticket.id))
      selectedIds.value = new Set([...selectedIds.value].filter((id) => visible.has(id)))
    } catch (caught) {
      if (isAbortError(caught)) return
      error.value = asApiError(caught)
      status.value = 'error'
    } finally {
      if (inFlight === controller) inFlight = null
    }
  }

  async function loadOverview(): Promise<void> {
    try {
      overview.value = await ticketsApi.overview()
    } catch {
      // The strip keeps its last known numbers; the list surfaces connectivity problems.
    }
  }

  function refresh(): Promise<void[]> {
    return Promise.all([load(), loadOverview()])
  }

  /** Mirrors a ticket edited in the drawer into its row, without refetching the page. */
  function syncFromDetail(detail: TicketDetail): void {
    const index = items.value.findIndex((ticket) => ticket.id === detail.id)
    if (index === -1) return
    const { description: _description, comments, history: _history, ...fields } = detail
    items.value[index] = { ...fields, commentCount: comments.length }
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
   * Not optimistic: the API answers with a count only and the change can move rows out of the
   * current filter, so the page and the overview are refetched instead.
   */
  async function bulkUpdate(changes: BulkChanges): Promise<boolean> {
    const ids = [...selectedIds.value]
    if (ids.length === 0 || bulkSaving.value) return false
    bulkSaving.value = true
    try {
      const { updated } = await ticketsApi.bulkUpdate({ ids, ...changes })
      toasts.success(`Updated ${updated} ${updated === 1 ? 'ticket' : 'tickets'}.`)
      await refresh()
      return true
    } catch (caught) {
      toasts.error(userMessage(caught))
      return false
    } finally {
      bulkSaving.value = false
    }
  }

  async function create(request: CreateTicketRequest): Promise<{ ok: true; ticket: TicketDetail } | { ok: false; error: ApiError }> {
    try {
      const ticket = await ticketsApi.create(request)
      toasts.success(`Ticket #${ticket.id} created.`)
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
    allOnPageSelected,
    setQuery,
    load,
    loadOverview,
    refresh,
    syncFromDetail,
    removeItem,
    toggleSelected,
    setPageSelected,
    clearSelection,
    bulkUpdate,
    create,
  }
})
