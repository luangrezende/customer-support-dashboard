<script setup lang="ts">
import { computed } from 'vue'
import { formatDay } from '@/lib/format'
import type { TrendPoint } from '@/types/ticket'

const props = defineProps<{ points: TrendPoint[] }>()

const weekday = new Intl.DateTimeFormat('en-US', { weekday: 'short', timeZone: 'UTC' })

const max = computed(() => Math.max(1, ...props.points.flatMap((point) => [point.created, point.resolved])))

function height(value: number): string {
  return `${(value / max.value) * 100}%`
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

/** Net change of the backlog over the window: positive means it grew. */
const backlog = computed(() => totals.value.created - totals.value.resolved)
const backlogText = computed(() => `Backlog ${backlog.value > 0 ? '+' : backlog.value < 0 ? '−' : '±'}${Math.abs(backlog.value)}`)
</script>

<template>
  <section aria-labelledby="trend-heading" class="panel flex flex-col p-4">
    <div class="flex flex-wrap items-baseline justify-between gap-x-3 gap-y-1">
      <h2 id="trend-heading" class="text-body font-semibold text-ink">
        <span class="inline-flex items-center gap-1.5"><span class="size-2 rounded-[2px] bg-ink-faint" aria-hidden="true" />Created</span>
        vs
        <span class="inline-flex items-center gap-1.5"><span class="size-2 rounded-[2px] bg-accent" aria-hidden="true" />resolved</span>
        <span class="font-normal text-ink-subtle"> · last 7 days</span>
      </h2>
      <p
        class="text-label font-semibold tabular-nums"
        :class="backlog > 0 ? 'text-risk' : 'text-ok'"
        :title="`${totals.created} created, ${totals.resolved} resolved in the last 7 days`"
      >
        {{ backlogText }}
      </p>
    </div>
    <p v-if="points.length === 0" class="mt-3 text-body text-ink-muted">No activity yet.</p>
    <template v-else>
      <ol
        class="mt-4 grid min-h-28 flex-1 gap-2"
        :style="{ gridTemplateColumns: `repeat(${points.length}, minmax(0, 1fr))` }"
        aria-hidden="true"
      >
        <li
          v-for="point in points"
          :key="point.date"
          class="flex flex-col"
          :title="`${formatDay(point.date)}: ${point.created} created, ${point.resolved} resolved`"
        >
          <div class="flex flex-1 items-end justify-center gap-0.5 border-b border-line">
            <span class="w-full max-w-3 rounded-t-[2px] bg-ink-faint" :style="{ height: height(point.created) }" />
            <span class="w-full max-w-3 rounded-t-[2px] bg-accent" :style="{ height: height(point.resolved) }" />
          </div>
          <span class="mt-1.5 text-center text-label text-ink-subtle">{{ dayLabel(point.date) }}</span>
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
