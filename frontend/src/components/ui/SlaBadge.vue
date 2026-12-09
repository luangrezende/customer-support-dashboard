<script setup lang="ts">
import { CircleCheck } from 'lucide-vue-next'
import { computed } from 'vue'
import { describeSla, formatDateTime } from '@/lib/format'
import { SLA_META } from '@/lib/ticketMeta'
import type { SlaState } from '@/types/ticket'

const props = defineProps<{
  createdAt: string
  dueAt: string
  resolvedAt: string | null
  now: number
  /** Drawer header: a full-width runway with the state and due time spelled out. */
  verbose?: boolean
}>()

const DAY = 86_400_000
const dueThisWeek = new Intl.DateTimeFormat('en-US', { weekday: 'short', hour: '2-digit', minute: '2-digit', hourCycle: 'h23' })
const dueLater = new Intl.DateTimeFormat('en-US', { month: 'short', day: 'numeric', hour: '2-digit', minute: '2-digit', hourCycle: 'h23' })

const STYLES: Record<SlaState, { fill: string; text: string }> = {
  breached: { fill: 'bg-breach-fill', text: 'font-semibold text-breach' },
  atRisk: { fill: 'bg-risk-fill', text: 'font-medium text-risk' },
  onTrack: { fill: 'bg-ink-faint', text: 'text-ink-muted' },
  met: { fill: 'bg-ok', text: 'text-ok' },
}

const sla = computed(() => describeSla(props, props.now))
const meta = computed(() => SLA_META[sla.value.state])
const style = computed(() => STYLES[sla.value.state])

/** Share of the SLA window already used; a breach always reads as a full bar. */
const used = computed(() => {
  if (sla.value.state === 'breached') return 1
  const start = Date.parse(props.createdAt)
  const window = Date.parse(props.dueAt) - start
  if (window <= 0) return 1
  const end = props.resolvedAt ? Math.min(props.now, Date.parse(props.resolvedAt)) : props.now
  return Math.min(1, Math.max(0, (end - start) / window))
})

const dueText = computed(() => {
  const due = Date.parse(props.dueAt)
  const format = Math.abs(due - props.now) < 6 * DAY ? dueThisWeek : dueLater
  return format.format(new Date(due)).replace(',', '')
})

const dueFull = computed(() => formatDateTime(props.dueAt))
const title = computed(() => `${meta.value.label}. Due ${dueFull.value}`)
</script>

<template>
  <div v-if="verbose" class="w-full" :title="title">
    <p class="flex items-baseline justify-between gap-3 text-body">
      <span class="inline-flex items-center gap-1.5 text-ink-muted">
        <CircleCheck v-if="sla.state === 'met'" class="size-3.5 self-center text-ok" aria-hidden="true" />
        <span :class="sla.state === 'onTrack' ? 'text-ink' : style.text">{{ meta.label }}</span>
        <span aria-hidden="true">·</span>
        <span>due {{ dueText }}</span>
      </span>
      <span v-if="sla.label !== meta.label" class="tabular-nums" :class="style.text">{{ sla.label }}</span>
    </p>
    <span class="mt-1.5 block h-1.5 w-full overflow-hidden rounded-full bg-line" aria-hidden="true">
      <span class="block h-full rounded-full" :class="style.fill" :style="{ width: `${used * 100}%` }" />
    </span>
  </div>

  <span v-else-if="sla.state === 'met'" class="inline-flex items-center gap-1.5 text-body whitespace-nowrap text-ok" :title="title">
    <CircleCheck class="size-3.5" aria-hidden="true" />
    Met
    <span class="sr-only">, due {{ dueFull }}</span>
  </span>

  <span v-else class="inline-flex items-center gap-2 text-body whitespace-nowrap" :title="title">
    <span class="block h-1 w-12 shrink-0 overflow-hidden rounded-full bg-line" aria-hidden="true">
      <span class="block h-full rounded-full" :class="style.fill" :style="{ width: `${used * 100}%` }" />
    </span>
    <span class="tabular-nums" :class="style.text">
      <span v-if="sla.label !== meta.label" class="sr-only">{{ meta.label }}:</span>
      {{ sla.label }}
      <span class="sr-only">, due {{ dueFull }}</span>
    </span>
  </span>
</template>
