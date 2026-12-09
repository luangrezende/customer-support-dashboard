<script setup lang="ts">
import { X } from 'lucide-vue-next'
import BaseButton from '@/components/ui/BaseButton.vue'
import { PRIORITY_META, STATUS_META } from '@/lib/ticketMeta'
import { TICKET_PRIORITIES, TICKET_STATUSES, UNASSIGNED } from '@/lib/ticketQuery'
import type { BulkChanges } from '@/stores/tickets'
import type { TicketPriority, TicketStatus } from '@/types/ticket'

defineProps<{
  count: number
  team: string[]
  saving: boolean
}>()

const emit = defineEmits<{ apply: [changes: BulkChanges]; clear: [] }>()

/** Each select is an action, not a value: it fires once and snaps back to its prompt. */
function pick(event: Event, toChanges: (value: string) => BulkChanges): void {
  const select = event.target as HTMLSelectElement
  const value = select.value
  select.value = ''
  if (value) emit('apply', toChanges(value))
}
</script>

<template>
  <div
    role="region"
    aria-label="Bulk actions"
    class="flex flex-col gap-2 border-b border-indigo-200 bg-indigo-50 px-4 py-2.5 sm:flex-row sm:flex-wrap sm:items-center"
  >
    <p class="text-sm font-medium text-indigo-900" aria-live="polite">
      {{ count }} {{ count === 1 ? 'ticket' : 'tickets' }} selected
    </p>
    <div class="grid grid-cols-1 gap-2 sm:flex sm:items-center">
      <label>
        <span class="sr-only">Set status for selected tickets</span>
        <select class="form-control sm:w-40" :disabled="saving" @change="pick($event, (v) => ({ status: v as TicketStatus }))">
          <option value="">Set status…</option>
          <option v-for="status in TICKET_STATUSES" :key="status" :value="status">{{ STATUS_META[status].label }}</option>
        </select>
      </label>
      <label>
        <span class="sr-only">Set priority for selected tickets</span>
        <select
          class="form-control sm:w-40"
          :disabled="saving"
          @change="pick($event, (v) => ({ priority: v as TicketPriority }))"
        >
          <option value="">Set priority…</option>
          <option v-for="priority in TICKET_PRIORITIES" :key="priority" :value="priority">
            {{ PRIORITY_META[priority].label }}
          </option>
        </select>
      </label>
      <label>
        <span class="sr-only">Assign selected tickets</span>
        <select
          class="form-control sm:w-44"
          :disabled="saving"
          @change="pick($event, (v) => ({ assignee: v === UNASSIGNED ? null : v }))"
        >
          <option value="">Assign to…</option>
          <option :value="UNASSIGNED">Nobody (unassign)</option>
          <option v-for="person in team" :key="person" :value="person">{{ person }}</option>
        </select>
      </label>
    </div>
    <BaseButton variant="ghost" size="sm" class="sm:ml-auto" @click="emit('clear')">
      <X class="size-4" aria-hidden="true" />
      Clear selection
    </BaseButton>
  </div>
</template>
