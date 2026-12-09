<script setup lang="ts">
import { X } from 'lucide-vue-next'
import { computed } from 'vue'
import MenuButton from '@/components/ui/MenuButton.vue'
import { PRIORITY_META, STATUS_META } from '@/lib/ticketMeta'
import { TICKET_PRIORITIES, TICKET_STATUSES, UNASSIGNED } from '@/lib/ticketQuery'
import type { BulkChanges } from '@/stores/tickets'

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

// The triggers sit on the dark bar, so they drop the light control surface.
const TRIGGER = 'border-white/20! bg-white/10! text-white! hover:bg-white/15! disabled:text-white/50!'
</script>

<template>
  <!-- Floats over the page, so selecting rows never shifts the list under the pointer. -->
  <div
    role="region"
    aria-label="Bulk actions"
    class="fixed inset-x-3 bottom-3 z-20 grid grid-cols-[1fr_auto] items-center gap-2 rounded-panel bg-ink p-2 pl-3.5 text-white shadow-overlay sm:inset-x-auto sm:left-1/2 sm:flex sm:-translate-x-1/2"
  >
    <!-- Announced by the always-mounted status region in the page; this one is mounted together with its text. -->
    <p class="text-body font-medium whitespace-nowrap tabular-nums">
      {{ count }} {{ count === 1 ? 'ticket' : 'tickets' }} selected
    </p>
    <button
      type="button"
      class="inline-grid size-control place-items-center rounded-control text-white/70 hover:bg-white/10 hover:text-white sm:order-last"
      aria-label="Clear selection"
      title="Clear selection (Esc)"
      @click="emit('clear')"
    >
      <X class="size-4" aria-hidden="true" />
    </button>
    <span class="hidden h-5 w-px bg-white/20 sm:block" aria-hidden="true" />
    <div class="col-span-2 flex gap-2 max-sm:[&>*]:flex-auto">
      <MenuButton
        label="Set status"
        :items="statusItems"
        :disabled="saving"
        placement="top"
        :trigger-class="TRIGGER"
        @select="(value) => emit('apply', { status: value })"
      />
      <MenuButton
        label="Set priority"
        :items="priorityItems"
        :disabled="saving"
        placement="top"
        :trigger-class="TRIGGER"
        @select="(value) => emit('apply', { priority: value })"
      />
      <MenuButton
        label="Assign"
        :items="assigneeItems"
        :disabled="saving"
        placement="top"
        align="end"
        :trigger-class="TRIGGER"
        @select="(value) => emit('apply', { assignee: value === UNASSIGNED ? null : value })"
      />
    </div>
  </div>
</template>
