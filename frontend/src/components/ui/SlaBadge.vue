<script setup lang="ts">
import { CircleAlert, CircleCheck, Clock, TriangleAlert } from 'lucide-vue-next'
import { computed } from 'vue'
import { describeSla, formatDateTime } from '@/lib/format'
import { SLA_META } from '@/lib/ticketMeta'

const props = defineProps<{
  createdAt: string
  dueAt: string
  resolvedAt: string | null
  now: number
  /** Spells out the state next to the time, for roomy layouts like the drawer. */
  verbose?: boolean
}>()

const ICONS = { breached: CircleAlert, atRisk: TriangleAlert, onTrack: Clock, met: CircleCheck }

const sla = computed(() => describeSla(props, props.now))
const meta = computed(() => SLA_META[sla.value.state])
const showStateText = computed(() => props.verbose && sla.value.label !== meta.value.label)
</script>

<template>
  <span
    class="inline-flex items-center gap-1 rounded-full px-2 py-0.5 text-xs font-medium whitespace-nowrap ring-1 ring-inset"
    :class="meta.badge"
    :title="`${meta.label}. Due ${formatDateTime(dueAt)}`"
  >
    <component :is="ICONS[sla.state]" class="size-3.5" aria-hidden="true" />
    <span v-if="showStateText">{{ meta.label }} ·</span>
    <span v-else-if="sla.label !== meta.label" class="sr-only">{{ meta.label }}:</span>
    {{ sla.label }}
  </span>
</template>
