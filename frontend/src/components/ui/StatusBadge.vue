<script setup lang="ts">
import { STATUS_META } from '@/lib/ticketMeta'
import type { TicketStatus } from '@/types/ticket'

defineProps<{ status: TicketStatus }>()
</script>

<template>
  <span
    class="inline-flex items-center gap-1.5 rounded-full px-2 py-0.5 text-xs font-medium whitespace-nowrap ring-1 ring-inset"
    :class="STATUS_META[status].badge"
  >
    <span class="size-1.5 rounded-full" :class="STATUS_META[status].dot" aria-hidden="true" />
    {{ STATUS_META[status].label }}
  </span>
</template>
