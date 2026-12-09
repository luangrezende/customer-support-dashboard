<script setup lang="ts">
import { computed } from 'vue'
import { RouterLink } from 'vue-router'
import { ATTENTION_VIEW, createDefaultQuery, queryKey, serializeTicketQuery, utcDay } from '@/lib/ticketQuery'
import type { TicketQuery } from '@/types/query'
import type { TicketOverview } from '@/types/ticket'

const props = defineProps<{
  overview: TicketOverview | null
  query: TicketQuery
  now: number
}>()

interface Tile {
  label: string
  hint: string
  value: (overview: TicketOverview) => number
  filter: Partial<TicketQuery>
  /** Colours the number when it needs attention. */
  alert?: string
}

const ACTIVE: Partial<TicketQuery> = { status: ['Open', 'InProgress'] }

const tiles = computed<Tile[]>(() => {
  const today = utcDay(props.now)
  return [
    {
      label: 'Needs attention',
      hint: 'Breached, at risk or unowned high',
      value: (o) => o.needsAttention,
      filter: { ...ATTENTION_VIEW },
      alert: 'text-red-700',
    },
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
      hint: 'Past the SLA, unresolved',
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
    { label: 'Created today', hint: 'Since 00:00 UTC', value: (o) => o.createdToday, filter: { createdFrom: today } },
    { label: 'Resolved today', hint: 'Since 00:00 UTC', value: (o) => o.resolvedToday, filter: { resolvedFrom: today } },
  ]
})

/** Tiles replace the filters but keep the user's sort and page size. */
function withoutFilters(): TicketQuery {
  const { sort, dir, pageSize } = props.query
  return { ...createDefaultQuery(), sort, dir, pageSize }
}

function tileQuery(tile: Tile): TicketQuery {
  return { ...withoutFilters(), ...tile.filter }
}

const currentKey = computed(() => queryKey({ ...props.query, page: 1 }))

function isActive(tile: Tile): boolean {
  return queryKey(tileQuery(tile)) === currentKey.value
}

/** A second click on the active tile clears it again. */
function target(tile: Tile) {
  return { name: 'tickets', query: serializeTicketQuery(isActive(tile) ? withoutFilters() : tileQuery(tile)) }
}
</script>

<template>
  <nav aria-label="Overview">
    <ul class="-mx-4 flex snap-x gap-2 overflow-x-auto px-4 pb-1 sm:mx-0 sm:grid sm:grid-cols-3 sm:overflow-visible sm:px-0 sm:pb-0 lg:grid-cols-5 xl:grid-cols-9">
      <li v-for="tile in tiles" :key="tile.label" class="w-36 shrink-0 snap-start sm:w-auto">
        <RouterLink
          :to="target(tile)"
          class="flex h-full flex-col rounded-lg border bg-white px-3.5 py-3 hover:border-slate-400"
          :class="isActive(tile) ? 'border-indigo-600 ring-1 ring-indigo-600' : 'border-slate-200'"
          :aria-current="isActive(tile) ? 'true' : undefined"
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
        </RouterLink>
      </li>
    </ul>
  </nav>
</template>
