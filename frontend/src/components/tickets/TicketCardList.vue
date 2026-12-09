<script setup lang="ts">
import AssigneeLabel from '@/components/ui/AssigneeLabel.vue'
import PriorityLabel from '@/components/ui/PriorityLabel.vue'
import SlaBadge from '@/components/ui/SlaBadge.vue'
import StatusBadge from '@/components/ui/StatusBadge.vue'
import { formatDateTime, formatRelativeTime } from '@/lib/format'
import { ticketNumber } from '@/lib/ticketMeta'
import type { TicketSummary } from '@/types/ticket'

defineProps<{
  tickets: TicketSummary[]
  selectedIds: ReadonlySet<number>
  openId: number | null
  now: number
  busy?: boolean
}>()

const emit = defineEmits<{ open: [id: number]; toggle: [id: number] }>()
</script>

<template>
  <ul class="divide-y divide-slate-100" :aria-busy="busy || undefined" :class="{ 'opacity-60': busy }" aria-label="Tickets">
    <li
      v-for="ticket in tickets"
      :key="ticket.id"
      class="flex gap-1 py-2 pr-4 pl-1"
      :class="{ 'bg-indigo-50': ticket.id === openId, 'bg-slate-50': selectedIds.has(ticket.id) && ticket.id !== openId }"
    >
      <label class="flex size-11 shrink-0 cursor-pointer items-center justify-center">
        <input
          type="checkbox"
          class="size-4 accent-indigo-600"
          :aria-label="`Select ticket ${ticketNumber(ticket.id)}`"
          :checked="selectedIds.has(ticket.id)"
          @change="emit('toggle', ticket.id)"
        />
      </label>
      <div class="min-w-0 flex-1 space-y-2 py-1.5">
        <button
          type="button"
          class="block min-h-11 w-full rounded text-left"
          :data-ticket-title="ticket.id"
          :aria-current="ticket.id === openId ? 'true' : undefined"
          @click="emit('open', ticket.id)"
        >
          <span class="block text-xs text-slate-600">
            <span class="font-mono">{{ ticketNumber(ticket.id) }}</span>
            <template v-if="ticket.customerName ?? ticket.customerEmail">
              · {{ ticket.customerName ?? ticket.customerEmail }}
            </template>
          </span>
          <span class="mt-0.5 block font-medium text-slate-900">{{ ticket.title }}</span>
        </button>
        <div class="flex flex-wrap items-center gap-x-3 gap-y-1.5">
          <StatusBadge :status="ticket.status" />
          <PriorityLabel :priority="ticket.priority" />
          <SlaBadge :created-at="ticket.createdAt" :due-at="ticket.dueAt" :resolved-at="ticket.resolvedAt" :now="now" />
        </div>
        <div class="flex items-center justify-between gap-3 text-xs text-slate-600">
          <AssigneeLabel :name="ticket.assignee" />
          <time :datetime="ticket.createdAt" :title="formatDateTime(ticket.createdAt)">
            Created {{ formatRelativeTime(ticket.createdAt, now) }}
          </time>
        </div>
      </div>
    </li>
  </ul>
</template>
