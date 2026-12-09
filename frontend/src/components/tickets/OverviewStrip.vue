<script setup lang="ts">
import { computed } from 'vue'
import type { FilterPatch } from '@/composables/useTicketRouting'
import { createDefaultQuery, queryKey } from '@/lib/ticketQuery'
import type { TicketQuery } from '@/types/query'
import type { TicketOverview } from '@/types/ticket'

const props = defineProps<{
  overview: TicketOverview | null
  query: TicketQuery
}>()

const emit = defineEmits<{ apply: [patch: FilterPatch] }>()

interface Tile {
  label: string
  hint: string
  value: (overview: TicketOverview) => number
  filter: FilterPatch
  /** Highlights the number when it needs attention. */
  alert?: string
}

const ACTIVE: FilterPatch = { status: ['Open', 'InProgress'] }

// The API has no date-range filter, so the "today" tiles show the matching queue sorted newest first.
const TILES: Tile[] = [
  { label: 'Open', hint: 'Waiting for a first response', value: (o) => o.open, filter: { status: ['Open'] } },
  { label: 'In progress', hint: 'Being worked on', value: (o) => o.inProgress, filter: { status: ['InProgress'] } },
  {
    label: 'High priority',
    hint: 'Unresolved, high priority',
    value: (o) => o.byPriority.high,
    filter: { ...ACTIVE, priority: ['High'] },
  },
  {
    label: 'At risk',
    hint: 'Under 25% of SLA time left',
    value: (o) => o.atRisk,
    filter: { sla: ['atRisk'] },
    alert: 'text-amber-700',
  },
  {
    label: 'Breached',
    hint: 'Past the SLA, still unresolved',
    value: (o) => o.breached,
    filter: { ...ACTIVE, sla: ['breached'] },
    alert: 'text-red-700',
  },
  {
    label: 'Unassigned',
    hint: 'Unresolved, nobody on it',
    value: (o) => o.unassigned,
    filter: { ...ACTIVE, assignee: 'unassigned' },
  },
  {
    label: 'Created today',
    hint: 'Newest tickets first',
    value: (o) => o.createdToday,
    filter: { sort: 'createdAt', dir: 'desc' },
  },
  {
    label: 'Resolved today',
    hint: 'Recently resolved first',
    value: (o) => o.resolvedToday,
    filter: { status: ['Resolved', 'Closed'], sort: 'updatedAt', dir: 'desc' },
  },
]

function withoutFilters(): TicketQuery {
  const { sort, dir, pageSize } = props.query
  return { ...createDefaultQuery(), sort, dir, pageSize }
}

function tileQuery(tile: Tile): TicketQuery {
  return { ...withoutFilters(), ...tile.filter }
}

const currentKey = computed(() => queryKey({ ...props.query, page: 1 }))

/** Sort-only tiles never look pressed: their state is indistinguishable from the plain list. */
function isToggle(tile: Tile): boolean {
  return !('sort' in tile.filter)
}

function isActive(tile: Tile): boolean {
  return isToggle(tile) && queryKey(tileQuery(tile)) === currentKey.value
}

function apply(tile: Tile): void {
  emit('apply', isActive(tile) ? withoutFilters() : tileQuery(tile))
}
</script>

<template>
  <section aria-labelledby="overview-heading">
    <h2 id="overview-heading" class="sr-only">Overview</h2>
    <ul class="-mx-4 flex snap-x gap-2 overflow-x-auto px-4 pb-1 sm:mx-0 sm:grid sm:grid-cols-4 sm:px-0 sm:pb-0 xl:grid-cols-8">
      <li v-for="tile in TILES" :key="tile.label" class="w-36 shrink-0 snap-start sm:w-auto">
        <button
          type="button"
          class="flex h-full w-full flex-col rounded-lg border bg-white px-3.5 py-3 text-left hover:border-slate-300"
          :class="isActive(tile) ? 'border-indigo-600 ring-1 ring-indigo-600' : 'border-slate-200'"
          :aria-pressed="isToggle(tile) ? isActive(tile) : undefined"
          :title="tile.hint"
          @click="apply(tile)"
        >
          <span class="text-xs font-medium text-slate-600">{{ tile.label }}</span>
          <span
            class="mt-1 text-2xl font-semibold tabular-nums"
            :class="overview && tile.alert && tile.value(overview) > 0 ? tile.alert : 'text-slate-900'"
          >
            <template v-if="overview">{{ tile.value(overview) }}</template>
            <span v-else class="inline-block h-7 w-8 rounded bg-slate-100 align-middle">
              <span class="sr-only">Loading</span>
            </span>
          </span>
          <span class="mt-0.5 text-xs text-slate-600">{{ tile.hint }}</span>
        </button>
      </li>
    </ul>
  </section>
</template>
