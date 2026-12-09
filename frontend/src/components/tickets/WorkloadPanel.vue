<script setup lang="ts">
import { computed } from 'vue'
import { RouterLink } from 'vue-router'
import AssigneeLabel from '@/components/ui/AssigneeLabel.vue'
import { createDefaultQuery, serializeTicketQuery, UNASSIGNED } from '@/lib/ticketQuery'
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

const bars = computed<Bar[]>(() =>
  props.rows
    .map((row) => {
      const name = row.assignee && row.assignee !== UNASSIGNED ? row.assignee : null
      return { ...row, name, filterValue: name ?? UNASSIGNED }
    })
    .sort((a, b) => b.open - a.open),
)

const scale = computed(() => Math.max(1, ...bars.value.map((bar) => bar.open)))

function width(count: number): string {
  return `${(count / scale.value) * 100}%`
}

function isActive(bar: Bar): boolean {
  return props.query.assignee === bar.filterValue
}

/** Opens that person's unresolved queue; clicking the active row goes back to everyone. */
function target(bar: Bar) {
  const { sort, dir, pageSize } = props.query
  const base: TicketQuery = { ...createDefaultQuery(), sort, dir, pageSize }
  const next: TicketQuery = isActive(bar)
    ? base
    : { ...base, status: ['Open', 'InProgress'], assignee: bar.filterValue }
  return { name: 'tickets', query: serializeTicketQuery(next) }
}
</script>

<template>
  <section aria-labelledby="workload-heading" class="rounded-panel border border-line bg-surface p-4">
    <div class="flex flex-wrap items-baseline justify-between gap-2">
      <h2 id="workload-heading" class="text-body font-semibold text-ink">Team workload</h2>
      <p class="flex items-center gap-3 text-label text-ink-muted" aria-hidden="true">
        <span class="inline-flex items-center gap-1"><span class="size-2 rounded-sm bg-breach-fill" />Breached</span>
        <span class="inline-flex items-center gap-1"><span class="size-2 rounded-sm bg-risk-fill" />At risk</span>
        <span class="inline-flex items-center gap-1"><span class="size-2 rounded-sm bg-ink-faint" />Other open</span>
      </p>
    </div>
    <p v-if="bars.length === 0" class="mt-3 text-body text-ink-muted">No unresolved tickets.</p>
    <ul v-else class="mt-3 space-y-1">
      <li v-for="bar in bars" :key="bar.filterValue">
        <RouterLink
          :to="target(bar)"
          class="grid grid-cols-[minmax(0,1fr)_auto] items-center gap-x-3 gap-y-1.5 rounded-control px-2 py-1.5 hover:bg-sunken sm:grid-cols-[minmax(0,10rem)_1fr_10rem]"
          :class="{ 'bg-accent-soft ring-1 ring-accent hover:bg-accent-soft': isActive(bar) }"
          :aria-current="isActive(bar) ? 'true' : undefined"
          :aria-label="`${bar.name ?? 'Unassigned'}: ${bar.open} open, ${bar.atRisk} at risk, ${bar.breached} breached`"
        >
          <AssigneeLabel :name="bar.name" />
          <span class="flex h-2.5 overflow-hidden rounded-full bg-line max-sm:order-last max-sm:col-span-2" aria-hidden="true">
            <span class="bg-breach-fill" :style="{ width: width(bar.breached) }" />
            <span class="bg-risk-fill" :style="{ width: width(bar.atRisk) }" />
            <span class="bg-ink-faint" :style="{ width: width(Math.max(0, bar.open - bar.atRisk - bar.breached)) }" />
          </span>
          <span class="flex items-baseline justify-end gap-2 text-right whitespace-nowrap tabular-nums" aria-hidden="true">
            <span v-if="bar.breached" class="text-label font-medium text-breach">{{ bar.breached }} breached</span>
            <span v-if="bar.atRisk" class="text-label font-medium text-risk">{{ bar.atRisk }} at risk</span>
            <span class="w-6 text-body font-semibold text-ink">{{ bar.open }}</span>
          </span>
        </RouterLink>
      </li>
    </ul>
  </section>
</template>
