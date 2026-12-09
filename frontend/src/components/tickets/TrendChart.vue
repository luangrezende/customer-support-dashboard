<script setup lang="ts">
import { computed } from 'vue'
import { formatDay } from '@/lib/format'
import type { TrendPoint } from '@/types/ticket'

const props = defineProps<{ points: TrendPoint[] }>()

const weekday = new Intl.DateTimeFormat('en-US', { weekday: 'short', timeZone: 'UTC' })

const max = computed(() => Math.max(1, ...props.points.flatMap((point) => [point.created, point.resolved])))

/** Leaves a line above the tallest bar for its value label. */
function height(value: number): string {
  return `calc((100% - 1rem) * ${value / max.value})`
}

function dayLabel(date: string): string {
  return weekday.format(new Date(`${date}T00:00:00Z`))
}

const totals = computed(() =>
  props.points.reduce(
    (sum, point) => ({ created: sum.created + point.created, resolved: sum.resolved + point.resolved }),
    { created: 0, resolved: 0 },
  ),
)
</script>

<template>
  <section aria-labelledby="trend-heading" class="rounded-lg border border-slate-200 bg-white p-4">
    <div class="flex flex-wrap items-baseline justify-between gap-2">
      <h2 id="trend-heading" class="text-sm font-semibold text-slate-900">Last 7 days</h2>
      <p class="flex items-center gap-3 text-xs text-slate-600">
        <span class="inline-flex items-center gap-1">
          <span class="size-2 rounded-sm bg-indigo-600" aria-hidden="true" />Created {{ totals.created }}
        </span>
        <span class="inline-flex items-center gap-1">
          <span class="size-2 rounded-sm bg-emerald-300" aria-hidden="true" />Resolved {{ totals.resolved }}
        </span>
      </p>
    </div>
    <p v-if="points.length === 0" class="mt-3 text-sm text-slate-600">No activity yet.</p>
    <template v-else>
      <ol
        class="mt-4 grid gap-1"
        :style="{ gridTemplateColumns: `repeat(${points.length}, minmax(0, 1fr))` }"
        aria-hidden="true"
      >
        <li v-for="point in points" :key="point.date" class="flex flex-col items-center">
          <div class="flex h-24 w-full items-end justify-center gap-0.5 border-b border-slate-200">
            <div class="flex h-full w-4 flex-col justify-end">
              <span class="text-center text-xs leading-4 text-slate-700 tabular-nums">{{ point.created }}</span>
              <span class="rounded-t-sm bg-indigo-600" :style="{ height: height(point.created) }" />
            </div>
            <div class="flex h-full w-4 flex-col justify-end">
              <span class="text-center text-xs leading-4 text-slate-700 tabular-nums">{{ point.resolved }}</span>
              <span class="rounded-t-sm bg-emerald-300" :style="{ height: height(point.resolved) }" />
            </div>
          </div>
          <span class="mt-1 text-xs text-slate-600">{{ dayLabel(point.date) }}</span>
        </li>
      </ol>
      <table class="sr-only">
        <caption>Tickets created and resolved per day</caption>
        <thead>
          <tr>
            <th scope="col">Day</th>
            <th scope="col">Created</th>
            <th scope="col">Resolved</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="point in points" :key="point.date">
            <th scope="row">{{ formatDay(point.date) }}</th>
            <td>{{ point.created }}</td>
            <td>{{ point.resolved }}</td>
          </tr>
        </tbody>
      </table>
    </template>
  </section>
</template>
