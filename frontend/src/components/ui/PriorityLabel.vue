<script setup lang="ts">
import { SignalHigh, SignalLow, SignalMedium } from 'lucide-vue-next'
import { PRIORITY_META } from '@/lib/ticketMeta'
import type { TicketPriority } from '@/types/ticket'

defineProps<{ priority: TicketPriority }>()

const ICONS = { High: SignalHigh, Medium: SignalMedium, Low: SignalLow }
</script>

<template>
  <span class="inline-flex items-center gap-1 text-sm font-medium whitespace-nowrap" :class="PRIORITY_META[priority].text">
    <component :is="ICONS[priority]" class="size-4" aria-hidden="true" />
    {{ PRIORITY_META[priority].label }}
  </span>
</template>
