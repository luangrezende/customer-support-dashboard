<script setup lang="ts">
import { CATEGORY_LABELS, PRIORITY_META, STATUS_META } from '@/lib/ticketMeta'
import { TICKET_CATEGORIES, TICKET_PRIORITIES, TICKET_STATUSES } from '@/lib/ticketQuery'
import type { TicketCategory, TicketChanges, TicketDetail, TicketPriority, TicketStatus } from '@/types/ticket'

const props = defineProps<{
  ticket: TicketDetail
  team: string[]
}>()

const emit = defineEmits<{ change: [changes: TicketChanges] }>()

function value(event: Event): string {
  return (event.target as HTMLSelectElement).value
}

function onAssignee(event: Event): void {
  const name = value(event)
  emit('change', { assignee: name === '' ? null : name })
}

/** Keeps a departed teammate visible instead of silently showing "Unassigned". */
const assigneeOptions = () =>
  props.ticket.assignee && !props.team.includes(props.ticket.assignee) ? [...props.team, props.ticket.assignee] : props.team
</script>

<template>
  <div class="grid grid-cols-2 gap-3">
    <label class="text-xs font-medium text-slate-600">
      Status
      <select
        class="form-control mt-1"
        :value="ticket.status"
        @change="emit('change', { status: value($event) as TicketStatus })"
      >
        <option v-for="status in TICKET_STATUSES" :key="status" :value="status">{{ STATUS_META[status].label }}</option>
      </select>
    </label>
    <label class="text-xs font-medium text-slate-600">
      Priority
      <select
        class="form-control mt-1"
        :value="ticket.priority"
        @change="emit('change', { priority: value($event) as TicketPriority })"
      >
        <option v-for="priority in TICKET_PRIORITIES" :key="priority" :value="priority">
          {{ PRIORITY_META[priority].label }}
        </option>
      </select>
    </label>
    <label class="text-xs font-medium text-slate-600">
      Assignee
      <select class="form-control mt-1" :value="ticket.assignee ?? ''" @change="onAssignee">
        <option value="">Unassigned</option>
        <option v-for="person in assigneeOptions()" :key="person" :value="person">{{ person }}</option>
      </select>
    </label>
    <label class="text-xs font-medium text-slate-600">
      Category
      <select
        class="form-control mt-1"
        :value="ticket.category"
        @change="emit('change', { category: value($event) as TicketCategory })"
      >
        <option v-for="category in TICKET_CATEGORIES" :key="category" :value="category">
          {{ CATEGORY_LABELS[category] }}
        </option>
      </select>
    </label>
  </div>
</template>
