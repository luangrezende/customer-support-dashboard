<script setup lang="ts">
import { Archive, Circle, CircleCheck, CircleDot } from 'lucide-vue-next'
import { STATUS_META } from '@/lib/ticketMeta'
import type { TicketStatus } from '@/types/ticket'

defineProps<{ status: TicketStatus }>()

// Status is near-colourless on purpose: the glyph carries it, colour is kept for SLA trouble.
const GLYPHS: Record<TicketStatus, { icon: typeof Circle; className: string }> = {
  Open: { icon: Circle, className: 'text-ink-muted' },
  InProgress: { icon: CircleDot, className: 'text-accent' },
  Resolved: { icon: CircleCheck, className: 'text-ok' },
  Closed: { icon: Archive, className: 'text-ink-faint' },
}
</script>

<template>
  <span class="inline-flex items-center gap-1.5 text-body whitespace-nowrap text-ink-muted">
    <component :is="GLYPHS[status].icon" class="size-3.5 shrink-0" :class="GLYPHS[status].className" stroke-width="2.25" aria-hidden="true" />
    {{ STATUS_META[status].label }}
  </span>
</template>
