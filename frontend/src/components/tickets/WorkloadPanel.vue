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
  <section aria-labelledby="workload-heading" class="rounded-lg border border-slate-200 bg-white p-4">
    <div class="flex flex-wrap items-baseline justify-between gap-2">
      <h2 id="workload-heading" class="text-sm font-semibold text-slate-900">Team workload</h2>
      <p class="flex items-center gap-3 text-xs text-slate-600" aria-hidden="true">
        <span class="inline-flex items-center gap-1"><span class="size-2 rounded-sm bg-red-600" />Breached</span>
        <span class="inline-flex items-center gap-1"><span class="size-2 rounded-sm bg-amber-500" />At risk</span>
        <span class="inline-flex items-center gap-1"><span class="size-2 rounded-sm bg-slate-300" />Other open</span>
      </p>
    </div>
    <p v-if="bars.length === 0" class="mt-3 text-sm text-slate-600">No unresolved tickets.</p>
    <ul v-else class="mt-3 space-y-1">
      <li v-for="bar in bars" :key="bar.filterValue">
        <RouterLink
          :to="target(bar)"
          class="grid grid-cols-[minmax(0,10rem)_1fr_auto] items-center gap-3 rounded-md px-2 py-1.5 hover:bg-slate-50"
          :class="{ 'bg-indigo-50 ring-1 ring-indigo-600 hover:bg-indigo-50': isActive(bar) }"
          :aria-current="isActive(bar) ? 'true' : undefined"
          :aria-label="`${bar.name ?? 'Unassigned'}: ${bar.open} open, ${bar.atRisk} at risk, ${bar.breached} breached`"
        >
          <AssigneeLabel :name="bar.name" />
          <span class="flex h-2.5 overflow-hidden rounded-full bg-slate-100" aria-hidden="true">
            <span class="bg-red-600" :style="{ width: width(bar.breached) }" />
            <span class="bg-amber-500" :style="{ width: width(bar.atRisk) }" />
            <span class="bg-slate-300" :style="{ width: width(Math.max(0, bar.open - bar.atRisk - bar.breached)) }" />
          </span>
          <span class="w-8 text-right text-sm font-medium text-slate-900 tabular-nums" aria-hidden="true">
            {{ bar.open }}
          </span>
        </RouterLink>
      </li>
    </ul>
  </section>
</template>
