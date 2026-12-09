<script setup lang="ts">
import { ArrowDown, ArrowUp, ArrowUpDown, MessageSquare } from 'lucide-vue-next'
import { computed } from 'vue'
import TicketRowMenu, { type RowAction } from '@/components/tickets/TicketRowMenu.vue'
import AssigneeLabel from '@/components/ui/AssigneeLabel.vue'
import BaseCheckbox from '@/components/ui/BaseCheckbox.vue'
import Chip from '@/components/ui/Chip.vue'
import PriorityLabel from '@/components/ui/PriorityLabel.vue'
import SlaBadge from '@/components/ui/SlaBadge.vue'
import StatusBadge from '@/components/ui/StatusBadge.vue'
import { formatDateTime, formatRelativeTime } from '@/lib/format'
import { ticketNumber } from '@/lib/ticketMeta'
import { attentionReason } from '@/lib/ticketQuery'
import type { SortDirection, SortField } from '@/types/query'
import type { TicketSummary } from '@/types/ticket'

const props = defineProps<{
  tickets: TicketSummary[]
  selectedIds: ReadonlySet<number>
  openId: number | null
  sort: SortField
  dir: SortDirection
  now: number
  busy?: boolean
  /** The Needs attention view: each row says why it is there. */
  attention?: boolean
}>()

const emit = defineEmits<{
  open: [id: number]
  toggle: [id: number]
  toggleAll: [selected: boolean]
  sort: [field: SortField]
  action: [ticket: TicketSummary, action: RowAction]
}>()

interface Column {
  label: string
  className: string
  sortField?: SortField
}

// SLA fits "12h overdue" beside the runway; narrower columns between lg and xl keep the title ~300 px at 1024.
const COLUMNS: Column[] = [
  { label: 'SLA due', className: 'w-38', sortField: 'dueAt' },
  { label: 'Ticket', className: 'w-auto' },
  { label: 'Status', className: 'w-30 xl:w-32', sortField: 'status' },
  { label: 'Priority', className: 'w-24 xl:w-26', sortField: 'priority' },
  { label: 'Assignee', className: 'w-36 xl:w-42' },
  { label: 'Created', className: 'w-22 xl:w-24', sortField: 'createdAt' },
]

const REASON_TONES = { Breached: 'breach', 'At risk': 'risk', 'High · unassigned': 'neutral' } as const

const allSelected = computed(() => props.tickets.length > 0 && props.tickets.every((t) => props.selectedIds.has(t.id)))
const someSelected = computed(() => props.tickets.some((t) => props.selectedIds.has(t.id)))

function ariaSort(field: SortField | undefined): 'ascending' | 'descending' | undefined {
  if (!field || props.sort !== field) return undefined
  return props.dir === 'asc' ? 'ascending' : 'descending'
}

function sortIcon(field: SortField) {
  if (props.sort !== field) return ArrowUpDown
  return props.dir === 'asc' ? ArrowUp : ArrowDown
}

function customer(ticket: TicketSummary): string | null {
  return ticket.customerName ?? ticket.customerEmail
}

function rowClass(ticket: TicketSummary): string {
  if (ticket.id === props.openId) return 'bg-accent-soft'
  if (props.selectedIds.has(ticket.id)) return 'bg-accent-soft/50 hover:bg-accent-soft/70'
  return 'hover:bg-sunken'
}

/** The whole row is a mouse target; the title button is the keyboard and screen reader target. */
function onRowClick(id: number, event: MouseEvent): void {
  if (event.target instanceof Element && event.target.closest('input, label, button, a, [role="menu"]')) return
  emit('open', id)
}
</script>

<template>
  <table
    class="w-full min-w-[960px] table-fixed border-separate border-spacing-0 text-body"
    :aria-busy="busy || undefined"
    :class="{ 'opacity-60': busy }"
  >
    <caption class="sr-only">
      Tickets
    </caption>
    <!-- Sticks under the 48 px app bar while the queue scrolls. -->
    <thead class="text-left text-label font-medium text-ink-muted">
      <tr>
        <th scope="col" class="sticky top-12 z-[5] w-10 border-b border-line bg-surface pl-2">
          <BaseCheckbox
            :model-value="allSelected"
            label="Select all tickets on this page"
            hide-label
            :indeterminate="!allSelected && someSelected"
            @update:model-value="(checked) => emit('toggleAll', checked)"
          />
        </th>
        <th
          v-for="column in COLUMNS"
          :key="column.label"
          scope="col"
          class="sticky top-12 z-[5] h-9 border-b border-line bg-surface px-3 font-medium"
          :class="column.className"
          :aria-sort="ariaSort(column.sortField)"
        >
          <button
            v-if="column.sortField"
            type="button"
            class="-mx-1 inline-flex items-center gap-1 rounded-[0.25rem] px-1 py-1 hover:text-ink pointer-coarse:min-h-11"
            :class="{ 'text-ink': sort === column.sortField }"
            @click="emit('sort', column.sortField)"
          >
            {{ column.label }}
            <component
              :is="sortIcon(column.sortField)"
              class="size-3.5"
              :class="sort === column.sortField ? 'text-ink' : 'text-ink-faint'"
              aria-hidden="true"
            />
          </button>
          <template v-else>{{ column.label }}</template>
        </th>
        <th scope="col" class="sticky top-12 z-[5] w-12 border-b border-line bg-surface">
          <span class="sr-only">Actions</span>
        </th>
      </tr>
    </thead>
    <tbody>
      <tr
        v-for="ticket in tickets"
        :key="ticket.id"
        class="h-14 cursor-pointer [&>td]:border-b [&>td]:border-line [&:last-child>td]:border-b-0"
        :class="rowClass(ticket)"
        @click="onRowClick(ticket.id, $event)"
      >
        <td
          class="pl-2"
          :class="{ 'shadow-[inset_2px_0_0_var(--color-accent)]': ticket.id === openId }"
        >
          <BaseCheckbox
            :model-value="selectedIds.has(ticket.id)"
            :label="`Select ticket ${ticketNumber(ticket.id)}`"
            hide-label
            @update:model-value="emit('toggle', ticket.id)"
          />
        </td>
        <td class="px-3">
          <SlaBadge :created-at="ticket.createdAt" :due-at="ticket.dueAt" :resolved-at="ticket.resolvedAt" :now="now" />
        </td>
        <td class="min-w-0 px-3">
          <button
            type="button"
            class="block max-w-full truncate rounded-[0.25rem] text-left font-medium text-ink hover:underline pointer-coarse:min-h-11"
            :title="ticket.title"
            :data-ticket-title="ticket.id"
            :aria-current="ticket.id === openId ? 'true' : undefined"
            @click="emit('open', ticket.id)"
          >
            {{ ticket.title }}
          </button>
          <div class="mt-0.5 flex min-w-0 items-center gap-2">
            <p class="min-w-0 truncate text-label text-ink-subtle">
              <span class="tabular-nums">{{ ticketNumber(ticket.id) }}</span>
              <template v-if="customer(ticket)"> · {{ customer(ticket) }}</template>
              · updated
              <time :datetime="ticket.updatedAt" :title="formatDateTime(ticket.updatedAt)">{{ formatRelativeTime(ticket.updatedAt, now) }}</time>
              <template v-if="ticket.commentCount">
                ·
                <MessageSquare class="inline size-3 align-[-2px]" aria-hidden="true" />
                {{ ticket.commentCount }}
                <span class="sr-only">{{ ticket.commentCount === 1 ? 'comment' : 'comments' }}</span>
              </template>
            </p>
            <Chip
              v-if="attention && attentionReason(ticket)"
              :tone="REASON_TONES[attentionReason(ticket)!]"
              class="shrink-0"
            >
              {{ attentionReason(ticket) }}
            </Chip>
          </div>
        </td>
        <td class="px-3"><StatusBadge :status="ticket.status" /></td>
        <td class="px-3"><PriorityLabel :priority="ticket.priority" /></td>
        <td class="min-w-0 px-3"><AssigneeLabel :name="ticket.assignee" class="max-w-full" /></td>
        <td class="px-3 text-ink-muted">
          <time :datetime="ticket.createdAt" :title="formatDateTime(ticket.createdAt)">
            {{ formatRelativeTime(ticket.createdAt, now) }}
          </time>
        </td>
        <td class="pr-2 text-right">
          <TicketRowMenu :id="ticket.id" class="inline-block" @action="(action) => emit('action', ticket, action)" />
        </td>
      </tr>
    </tbody>
  </table>
</template>
