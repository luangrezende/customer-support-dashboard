<script setup lang="ts">
import TicketRowMenu, { type RowAction } from '@/components/tickets/TicketRowMenu.vue'
import BaseCheckbox from '@/components/ui/BaseCheckbox.vue'
import Chip from '@/components/ui/Chip.vue'
import PriorityLabel from '@/components/ui/PriorityLabel.vue'
import SlaBadge from '@/components/ui/SlaBadge.vue'
import StatusBadge from '@/components/ui/StatusBadge.vue'
import UserAvatar from '@/components/ui/UserAvatar.vue'
import { ticketNumber } from '@/lib/ticketMeta'
import { attentionReason } from '@/lib/ticketQuery'
import type { TicketSummary } from '@/types/ticket'

const props = defineProps<{
  tickets: TicketSummary[]
  selectedIds: ReadonlySet<number>
  openId: number | null
  now: number
  busy?: boolean
  attention?: boolean
}>()

const emit = defineEmits<{ open: [id: number]; toggle: [id: number]; action: [ticket: TicketSummary, action: RowAction] }>()

const REASON_TONES = { Breached: 'breach', 'At risk': 'risk', 'High · unassigned': 'neutral' } as const

function cardClass(ticket: TicketSummary): string {
  if (ticket.id === props.openId) return 'bg-accent-soft shadow-[inset_2px_0_0_var(--color-accent)]'
  return props.selectedIds.has(ticket.id) ? 'bg-accent-soft/50' : ''
}
</script>

<template>
  <ul :aria-busy="busy || undefined" :class="{ 'opacity-60': busy }" aria-label="Tickets">
    <li
      v-for="ticket in tickets"
      :key="ticket.id"
      class="grid grid-cols-[auto_minmax(0,1fr)_auto] border-b border-line py-1.5 pr-1 pl-1 last:border-b-0"
      :class="cardClass(ticket)"
    >
      <BaseCheckbox
        :model-value="selectedIds.has(ticket.id)"
        :label="`Select ticket ${ticketNumber(ticket.id)}`"
        hide-label
        @update:model-value="emit('toggle', ticket.id)"
      />
      <button
        type="button"
        class="min-h-11 min-w-0 rounded-[0.25rem] py-1 text-left"
        :data-ticket-title="ticket.id"
        :aria-current="ticket.id === openId ? 'true' : undefined"
        @click="emit('open', ticket.id)"
      >
        <span class="block truncate text-label text-ink-subtle">
          <span class="tabular-nums">{{ ticketNumber(ticket.id) }}</span>
          <template v-if="ticket.customerName ?? ticket.customerEmail"> · {{ ticket.customerName ?? ticket.customerEmail }}</template>
        </span>
        <span class="mt-0.5 line-clamp-2 font-medium text-ink">{{ ticket.title }}</span>
      </button>
      <TicketRowMenu :id="ticket.id" @action="(action) => emit('action', ticket, action)" />
      <div class="col-start-2 col-end-4 flex flex-wrap items-center gap-x-2.5 gap-y-1.5 pr-2 pb-2">
        <SlaBadge :created-at="ticket.createdAt" :due-at="ticket.dueAt" :resolved-at="ticket.resolvedAt" :now="now" />
        <PriorityLabel :priority="ticket.priority" />
        <StatusBadge :status="ticket.status" />
        <span class="ml-auto inline-flex items-center" :title="ticket.assignee ?? 'Unassigned'">
          <UserAvatar :name="ticket.assignee" size="sm" />
          <span class="sr-only">{{ ticket.assignee ?? 'Unassigned' }}</span>
        </span>
        <Chip v-if="attention && attentionReason(ticket)" :tone="REASON_TONES[attentionReason(ticket)!]" class="basis-auto">
          {{ attentionReason(ticket) }}
        </Chip>
      </div>
    </li>
  </ul>
</template>
