<script setup lang="ts">
import { nextTick, watch } from 'vue'
import BaseSelect from '@/components/ui/BaseSelect.vue'
import { CATEGORY_LABELS, PRIORITY_META, STATUS_META } from '@/lib/ticketMeta'
import { TICKET_CATEGORIES, TICKET_PRIORITIES, TICKET_STATUSES } from '@/lib/ticketQuery'
import type { TicketCategory, TicketChanges, TicketDetail, TicketPriority, TicketStatus } from '@/types/ticket'

const props = defineProps<{
  ticket: TicketDetail
  team: string[]
  /** Set while a write is on the wire or a conflict is unresolved. */
  disabled: boolean
}>()

const emit = defineEmits<{ change: [changes: TicketChanges] }>()

// Disabling a focused select drops focus to the page, so it is handed back once the controls re-enable.
let changedControl: HTMLElement | null = null

function change(changes: TicketChanges): void {
  changedControl = document.activeElement instanceof HTMLElement ? document.activeElement : null
  emit('change', changes)
}

watch(
  () => props.disabled,
  async (disabled) => {
    if (disabled) return
    await nextTick()
    if (document.activeElement === document.body) changedControl?.focus()
    changedControl = null
  },
)

/** Keeps a departed teammate visible instead of silently showing "Unassigned". */
const assigneeOptions = () =>
  props.ticket.assignee && !props.team.includes(props.ticket.assignee) ? [...props.team, props.ticket.assignee] : props.team
</script>

<template>
  <div class="grid grid-cols-2 gap-3" :aria-busy="disabled || undefined">
    <label class="text-label font-medium text-ink-muted">
      Status
      <BaseSelect
        class="mt-1"
        :model-value="ticket.status"
        :disabled="disabled"
        @update:model-value="(value) => change({ status: value as TicketStatus })"
      >
        <option v-for="status in TICKET_STATUSES" :key="status" :value="status">{{ STATUS_META[status].label }}</option>
      </BaseSelect>
    </label>
    <label class="text-label font-medium text-ink-muted">
      Priority
      <BaseSelect
        class="mt-1"
        :model-value="ticket.priority"
        :disabled="disabled"
        @update:model-value="(value) => change({ priority: value as TicketPriority })"
      >
        <option v-for="priority in TICKET_PRIORITIES" :key="priority" :value="priority">
          {{ PRIORITY_META[priority].label }}
        </option>
      </BaseSelect>
    </label>
    <label class="text-label font-medium text-ink-muted">
      Assignee
      <BaseSelect
        class="mt-1"
        :model-value="ticket.assignee ?? ''"
        :disabled="disabled"
        @update:model-value="(value) => change({ assignee: value || null })"
      >
        <option value="">Unassigned</option>
        <option v-for="person in assigneeOptions()" :key="person" :value="person">{{ person }}</option>
      </BaseSelect>
    </label>
    <label class="text-label font-medium text-ink-muted">
      Category
      <BaseSelect
        class="mt-1"
        :model-value="ticket.category"
        :disabled="disabled"
        @update:model-value="(value) => change({ category: value as TicketCategory })"
      >
        <option v-for="category in TICKET_CATEGORIES" :key="category" :value="category">
          {{ CATEGORY_LABELS[category] }}
        </option>
      </BaseSelect>
    </label>
  </div>
</template>
