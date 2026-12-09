<script setup lang="ts">
import { computed } from 'vue'
import { formatDay } from '@/lib/format'
import type { TrendPoint } from '@/types/ticket'

const props = defineProps<{ points: TrendPoint[] }>()

const WIDTH = 280
const HEIGHT = 120
const LABEL_SPACE = 2
const BAR = 10
const GAP = 2

const weekday = new Intl.DateTimeFormat('en-US', { weekday: 'short', timeZone: 'UTC' })

const max = computed(() => Math.max(1, ...props.points.flatMap((point) => [point.created, point.resolved])))
const slot = computed(() => WIDTH / Math.max(1, props.points.length))

function barHeight(value: number): number {
  return (value / max.value) * (HEIGHT - LABEL_SPACE - 4)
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
          <span class="size-2 rounded-sm bg-emerald-600" aria-hidden="true" />Resolved {{ totals.resolved }}
        </span>
      </p>
    </div>
    <p v-if="points.length === 0" class="mt-3 text-sm text-slate-600">No activity yet.</p>
    <template v-else>
      <svg :viewBox="`0 0 ${WIDTH} ${HEIGHT}`" class="mt-3 h-28 w-full" preserveAspectRatio="none" aria-hidden="true">
        <line x1="0" :x2="WIDTH" :y1="HEIGHT - LABEL_SPACE" :y2="HEIGHT - LABEL_SPACE" class="stroke-slate-200" />
        <g v-for="(point, index) in points" :key="point.date">
          <rect
            :x="index * slot + slot / 2 - BAR - GAP / 2"
            :y="HEIGHT - LABEL_SPACE - barHeight(point.created)"
            :width="BAR"
            :height="barHeight(point.created)"
            rx="1.5"
            class="fill-indigo-600"
          />
          <rect
            :x="index * slot + slot / 2 + GAP / 2"
            :y="HEIGHT - LABEL_SPACE - barHeight(point.resolved)"
            :width="BAR"
            :height="barHeight(point.resolved)"
            rx="1.5"
            class="fill-emerald-600"
          />
        </g>
      </svg>
      <ol class="mt-1 grid text-center text-xs text-slate-600" :style="{ gridTemplateColumns: `repeat(${points.length}, 1fr)` }" aria-hidden="true">
        <li v-for="point in points" :key="point.date">{{ dayLabel(point.date) }}</li>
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
