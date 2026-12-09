<script setup lang="ts">
import { ArrowDown, ArrowUp, ArrowUpDown, MessageSquare } from 'lucide-vue-next'
import { computed } from 'vue'
import AssigneeLabel from '@/components/ui/AssigneeLabel.vue'
import PriorityLabel from '@/components/ui/PriorityLabel.vue'
import SlaBadge from '@/components/ui/SlaBadge.vue'
import StatusBadge from '@/components/ui/StatusBadge.vue'
import { formatDateTime, formatRelativeTime } from '@/lib/format'
import { ticketNumber } from '@/lib/ticketMeta'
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
}>()

const emit = defineEmits<{
  open: [id: number]
  toggle: [id: number]
  toggleAll: [selected: boolean]
  sort: [field: SortField]
}>()

interface Column {
  label: string
  className: string
  sortField?: SortField
}

const COLUMNS: Column[] = [
  { label: 'ID', className: 'w-20' },
  { label: 'Ticket', className: 'w-auto' },
  { label: 'Status', className: 'w-32', sortField: 'status' },
  { label: 'Priority', className: 'w-28', sortField: 'priority' },
  { label: 'Assignee', className: 'w-44' },
  { label: 'SLA due', className: 'w-36', sortField: 'dueAt' },
  { label: 'Updated', className: 'w-28', sortField: 'updatedAt' },
]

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

/** The whole row is a mouse target; the title button is the keyboard and screen reader target. */
function onRowClick(id: number, event: MouseEvent): void {
  if (event.target instanceof Element && event.target.closest('input, label, button, a')) return
  emit('open', id)
}
</script>

<template>
  <div class="overflow-x-auto">
    <table
      class="w-full min-w-[960px] table-fixed border-collapse text-sm"
      :aria-busy="busy || undefined"
      :class="{ 'opacity-60': busy }"
    >
      <caption class="sr-only">
        Tickets
      </caption>
      <thead class="border-b border-slate-200 bg-slate-50 text-left text-xs font-medium text-slate-600">
        <tr>
          <th scope="col" class="w-12 py-2 pl-4">
            <input
              type="checkbox"
              class="size-4 accent-indigo-600"
              aria-label="Select all tickets on this page"
              :checked="allSelected"
              :indeterminate="!allSelected && someSelected"
              @change="emit('toggleAll', ($event.target as HTMLInputElement).checked)"
            />
          </th>
          <th
            v-for="column in COLUMNS"
            :key="column.label"
            scope="col"
            class="px-3 py-2"
            :class="column.className"
            :aria-sort="ariaSort(column.sortField)"
          >
            <button
              v-if="column.sortField"
              type="button"
              class="-mx-1 inline-flex items-center gap-1 rounded px-1 py-1 hover:text-slate-900"
              @click="emit('sort', column.sortField)"
            >
              {{ column.label }}
              <component
                :is="sortIcon(column.sortField)"
                class="size-3.5"
                :class="sort === column.sortField ? 'text-slate-900' : 'text-slate-400'"
                aria-hidden="true"
              />
            </button>
            <template v-else>{{ column.label }}</template>
          </th>
        </tr>
      </thead>
      <tbody class="divide-y divide-slate-100">
        <tr
          v-for="ticket in tickets"
          :key="ticket.id"
          class="cursor-pointer hover:bg-slate-50"
          :class="{
            'bg-indigo-50 hover:bg-indigo-50': ticket.id === openId,
            'bg-slate-50': selectedIds.has(ticket.id) && ticket.id !== openId,
          }"
          @click="onRowClick(ticket.id, $event)"
        >
          <td class="py-3 pl-4">
            <input
              type="checkbox"
              class="size-4 accent-indigo-600"
              :aria-label="`Select ticket ${ticketNumber(ticket.id)}`"
              :checked="selectedIds.has(ticket.id)"
              @change="emit('toggle', ticket.id)"
            />
          </td>
          <td class="px-3 py-3 font-mono text-xs text-slate-600 tabular-nums">{{ ticketNumber(ticket.id) }}</td>
          <td class="min-w-0 px-3 py-3">
            <button
              type="button"
              class="block max-w-full truncate rounded text-left font-medium text-slate-900 hover:underline"
              :aria-current="ticket.id === openId ? 'true' : undefined"
              @click="emit('open', ticket.id)"
            >
              {{ ticket.title }}
            </button>
            <p class="mt-0.5 flex items-center gap-2 text-xs text-slate-600">
              <span class="truncate">{{ ticket.customerName ?? ticket.customerEmail }}</span>
              <span v-if="ticket.commentCount" class="inline-flex shrink-0 items-center gap-0.5">
                <MessageSquare class="size-3" aria-hidden="true" />
                {{ ticket.commentCount }}
                <span class="sr-only">{{ ticket.commentCount === 1 ? 'comment' : 'comments' }}</span>
              </span>
            </p>
          </td>
          <td class="px-3 py-3"><StatusBadge :status="ticket.status" /></td>
          <td class="px-3 py-3"><PriorityLabel :priority="ticket.priority" /></td>
          <td class="px-3 py-3"><AssigneeLabel :name="ticket.assignee" /></td>
          <td class="px-3 py-3">
            <SlaBadge :created-at="ticket.createdAt" :due-at="ticket.dueAt" :resolved-at="ticket.resolvedAt" :now="now" />
          </td>
          <td class="px-3 py-3 text-slate-600">
            <time :datetime="ticket.updatedAt" :title="formatDateTime(ticket.updatedAt)">
              {{ formatRelativeTime(ticket.updatedAt, now) }}
            </time>
          </td>
        </tr>
      </tbody>
    </table>
  </div>
</template>
