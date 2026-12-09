<script setup lang="ts">
import { X } from 'lucide-vue-next'
import { computed } from 'vue'
import BaseButton from '@/components/ui/BaseButton.vue'
import MenuButton from '@/components/ui/MenuButton.vue'
import { PRIORITY_META, STATUS_META } from '@/lib/ticketMeta'
import { TICKET_PRIORITIES, TICKET_STATUSES, UNASSIGNED } from '@/lib/ticketQuery'
import type { BulkChanges } from '@/stores/tickets'
import type { TicketPriority, TicketStatus } from '@/types/ticket'

const props = defineProps<{
  count: number
  team: string[]
  saving: boolean
}>()

const emit = defineEmits<{ apply: [changes: BulkChanges]; clear: [] }>()

const statusItems = TICKET_STATUSES.map((value) => ({ value, label: STATUS_META[value].label }))
const priorityItems = TICKET_PRIORITIES.map((value) => ({ value, label: PRIORITY_META[value].label }))
const assigneeItems = computed(() => [
  { value: UNASSIGNED, label: 'Nobody (unassign)' },
  ...props.team.map((name) => ({ value: name, label: name })),
])
</script>

<template>
  <div
    role="region"
    aria-label="Bulk actions"
    class="flex flex-col gap-2 border-b border-accent-line bg-accent-soft px-4 py-2.5 sm:flex-row sm:flex-wrap sm:items-center"
  >
    <p class="text-body font-medium text-accent" aria-live="polite">
      {{ count }} {{ count === 1 ? 'ticket' : 'tickets' }} selected
    </p>
    <div class="grid grid-cols-1 gap-2 sm:flex sm:items-center">
      <MenuButton
        label="Set status"
        :items="statusItems"
        :disabled="saving"
        @select="(value) => emit('apply', { status: value as TicketStatus })"
      />
      <MenuButton
        label="Set priority"
        :items="priorityItems"
        :disabled="saving"
        @select="(value) => emit('apply', { priority: value as TicketPriority })"
      />
      <MenuButton
        label="Assign"
        :items="assigneeItems"
        :disabled="saving"
        @select="(value) => emit('apply', { assignee: value === UNASSIGNED ? null : value })"
      />
    </div>
    <BaseButton variant="ghost" size="sm" class="sm:ml-auto" @click="emit('clear')">
      <X class="size-4" aria-hidden="true" />
      Clear selection
    </BaseButton>
  </div>
</template>
