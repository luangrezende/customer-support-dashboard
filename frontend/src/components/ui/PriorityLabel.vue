<script setup lang="ts">
import { PRIORITY_META } from '@/lib/ticketMeta'
import type { TicketPriority } from '@/types/ticket'

defineProps<{ priority: TicketPriority }>()

const BARS = [
  { level: 1, height: 'h-1.5' },
  { level: 2, height: 'h-2.5' },
  { level: 3, height: 'h-3.5' },
] as const
</script>

<template>
  <span
    class="inline-flex items-center gap-2 text-body whitespace-nowrap"
    :class="priority === 'High' ? 'font-medium text-ink' : 'text-ink-muted'"
  >
    <span class="inline-flex h-3.5 items-end gap-0.5" aria-hidden="true">
      <span
        v-for="bar in BARS"
        :key="bar.level"
        class="w-[3px] rounded-[1px]"
        :class="[bar.height, bar.level <= PRIORITY_META[priority].level ? 'bg-ink' : 'bg-line-strong']"
      />
    </span>
    {{ PRIORITY_META[priority].label }}
  </span>
</template>
