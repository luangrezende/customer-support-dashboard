import { computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { hasActiveFilters, parseTicketQuery, resetFilters, serializeTicketQuery } from '@/lib/ticketQuery'
import type { TicketQuery } from '@/types/query'

export type FilterPatch = Partial<TicketQuery>

/** Reads and writes the list state in the URL; the drawer route keeps the same query. */
export function useTicketRouting() {
  const route = useRoute()
  const router = useRouter()

  const query = computed(() => parseTicketQuery(route.query))
  const openTicketId = computed(() => (route.name === 'ticket' ? Number(route.params.id) : null))
  const filtersActive = computed(() => hasActiveFilters(query.value))

  /** Any change other than paging sends the user back to page 1. */
  function updateQuery(patch: FilterPatch, options: { replace?: boolean } = {}) {
    const next: TicketQuery = { ...query.value, page: 1, ...patch }
    const location = { query: serializeTicketQuery(next) }
    return options.replace ? router.replace(location) : router.push(location)
  }

  function clearFilters() {
    return updateQuery({ ...resetFilters(query.value), attention: query.value.attention })
  }

  /** `edit` asks the drawer to open its edit form; the drawer drops the key again once it has. */
  function openTicket(id: number, options: { replace?: boolean; edit?: boolean } = {}) {
    const query = options.edit ? { ...route.query, edit: '1' } : route.query
    const location = { name: 'ticket', params: { id: String(id) }, query }
    return options.replace ? router.replace(location) : router.push(location)
  }

  function closeTicket() {
    return router.push({ name: 'tickets', query: route.query })
  }

  return { query, openTicketId, filtersActive, updateQuery, clearFilters, openTicket, closeTicket }
}
