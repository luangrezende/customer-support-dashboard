<script setup lang="ts">
import { computed } from 'vue'
import { RouterLink } from 'vue-router'
import AssigneeLabel from '@/components/ui/AssigneeLabel.vue'
import { ACTIVE_STATUSES, resetFilters, ticketsLocation, UNASSIGNED } from '@/lib/ticketQuery'
import type { TicketQuery } from '@/types/query'
import type { WorkloadRow } from '@/types/ticket'

const props = defineProps<{
  rows: WorkloadRow[]
  query: TicketQuery
}>()

interface Bar {
  name: string | null
  filterValue: string
  open: number
  atRisk: number
  breached: number
}

function toBar(row: WorkloadRow): Bar {
  const name = row.assignee && row.assignee !== UNASSIGNED ? row.assignee : null
  return { ...row, name, filterValue: name ?? UNASSIGNED }
}

/** Nobody's queue is pinned on top; people follow, most urgent first. */
const unassigned = computed(() => props.rows.map(toBar).find((bar) => bar.name === null) ?? null)
const people = computed(() =>
  props.rows
    .map(toBar)
    .filter((bar) => bar.name !== null)
    .sort((a, b) => b.breached - a.breached || b.atRisk - a.atRisk || b.open - a.open),
)
const bars = computed(() => (unassigned.value ? [unassigned.value, ...people.value] : people.value))

const scale = computed(() => Math.max(1, ...bars.value.map((bar) => bar.open)))

function width(count: number): string {
  return `${(count / scale.value) * 100}%`
}

function isActive(bar: Bar): boolean {
  return props.query.assignee === bar.filterValue
}

/** Opens that person's unresolved queue; clicking the active row goes back to everyone. */
function target(bar: Bar) {
  const base = resetFilters(props.query)
  return ticketsLocation(isActive(bar) ? base : { ...base, ...ACTIVE_STATUSES, assignee: bar.filterValue })
}

function detail(bar: Bar): string {
  const parts = []
  if (bar.breached) parts.push(`${bar.breached} breached`)
  if (bar.atRisk) parts.push(`${bar.atRisk} at risk`)
  return parts.join(' · ')
}
</script>

<template>
  <section aria-labelledby="workload-heading" class="panel flex flex-col p-4">
    <div class="flex items-baseline justify-between gap-2">
      <h2 id="workload-heading" class="text-body font-semibold text-ink">Team workload</h2>
      <p class="text-label text-ink-subtle">Unresolved tickets</p>
    </div>
    <p v-if="bars.length === 0" class="mt-3 text-body text-ink-muted">No unresolved tickets.</p>
    <ul v-else class="-mx-2 mt-2 flex flex-1 flex-col">
      <li
        v-for="bar in bars"
        :key="bar.filterValue"
        :class="{ 'mb-1 border-b border-line pb-1': bar.name === null && people.length > 0 }"
      >
        <RouterLink
          :to="target(bar)"
          class="grid min-h-8 grid-cols-[minmax(0,1fr)_auto] items-center gap-x-3 rounded-control px-2 py-1 hover:bg-sunken max-sm:min-h-11 sm:grid-cols-[minmax(0,9.5rem)_minmax(0,1fr)_8.5rem_1.75rem]"
          :class="{ 'bg-accent-soft hover:bg-accent-soft': isActive(bar) }"
          :aria-current="isActive(bar) ? 'true' : undefined"
        >
          <AssigneeLabel :name="bar.name" />
          <span class="flex h-1.5 overflow-hidden rounded-full bg-line max-sm:order-last max-sm:col-span-2 max-sm:mt-1" aria-hidden="true">
            <span class="bg-breach-fill" :style="{ width: width(bar.breached) }" />
            <span class="bg-risk-fill" :style="{ width: width(bar.atRisk) }" />
            <span class="bg-ink-faint" :style="{ width: width(Math.max(0, bar.open - bar.atRisk - bar.breached)) }" />
          </span>
          <!-- The text, not only the bar colours, tells breached from at risk, so it stays on phones (under the bar). -->
          <span class="text-label text-ink-subtle max-sm:order-last max-sm:col-span-2 max-sm:empty:hidden sm:truncate sm:text-right">{{ detail(bar) }}</span>
          <span class="text-right text-body font-semibold text-ink tabular-nums">{{ bar.open }}<span class="sr-only"> open</span></span>
        </RouterLink>
      </li>
    </ul>
  </section>
</template>
