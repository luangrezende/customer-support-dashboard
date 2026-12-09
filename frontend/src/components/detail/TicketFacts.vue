<script setup lang="ts">
import { computed, nextTick, useId, watch } from 'vue'
import AssigneeLabel from '@/components/ui/AssigneeLabel.vue'
import PriorityLabel from '@/components/ui/PriorityLabel.vue'
import StatusBadge from '@/components/ui/StatusBadge.vue'
import { formatDateTime, formatRelativeTime } from '@/lib/format'
import { CATEGORY_LABELS, PRIORITY_META, STATUS_META } from '@/lib/ticketMeta'
import { TICKET_CATEGORIES, TICKET_PRIORITIES, TICKET_STATUSES } from '@/lib/ticketQuery'
import type { TicketChanges, TicketDetail } from '@/types/ticket'
import FactSelect from './FactSelect.vue'

const props = defineProps<{
  ticket: TicketDetail
  team: string[]
  /** Set while a write is on the wire or a conflict is unresolved. */
  disabled: boolean
  now: number
}>()

const emit = defineEmits<{ change: [changes: TicketChanges] }>()

const id = useId()
const ids = { status: `${id}-status`, priority: `${id}-priority`, assignee: `${id}-assignee`, category: `${id}-category` }
const compactDate = new Intl.DateTimeFormat('en-US', { month: 'short', day: 'numeric', hour: '2-digit', minute: '2-digit', hourCycle: 'h23' })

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
const assigneeOptions = computed(() =>
  props.ticket.assignee && !props.team.includes(props.ticket.assignee) ? [...props.team, props.ticket.assignee] : props.team,
)

const dates = computed(() =>
  [
    { label: 'Created', at: props.ticket.createdAt },
    { label: 'Updated', at: props.ticket.updatedAt },
    ...(props.ticket.resolvedAt ? [{ label: 'Resolved', at: props.ticket.resolvedAt }] : []),
  ].map((date) => ({ ...date, short: compactDate.format(new Date(date.at)).replace(',', ''), full: formatDateTime(date.at) })),
)

const row = 'grid min-h-control-sm grid-cols-[7rem_1fr] items-center gap-x-2 sm:grid-cols-[5.5rem_1fr]'
const term = 'text-body text-ink-subtle'
</script>

<template>
  <dl class="grid gap-x-8 gap-y-0.5 sm:grid-cols-2" :aria-busy="disabled || undefined">
    <div>
      <div :class="row">
        <dt :class="term"><label :for="ids.status">Status</label></dt>
        <dd class="min-w-0">
          <FactSelect :id="ids.status" :model-value="ticket.status" :disabled="disabled" @change="(status) => change({ status })">
            <StatusBadge :status="ticket.status" class="text-ink!" />
            <template #options>
              <option v-for="status in TICKET_STATUSES" :key="status" :value="status">{{ STATUS_META[status].label }}</option>
            </template>
          </FactSelect>
        </dd>
      </div>
      <div :class="row">
        <dt :class="term"><label :for="ids.priority">Priority</label></dt>
        <dd class="min-w-0">
          <FactSelect
            :id="ids.priority"
            :model-value="ticket.priority"
            :disabled="disabled"
            @change="(priority) => change({ priority })"
          >
            <PriorityLabel :priority="ticket.priority" />
            <template #options>
              <option v-for="priority in TICKET_PRIORITIES" :key="priority" :value="priority">
                {{ PRIORITY_META[priority].label }}
              </option>
            </template>
          </FactSelect>
        </dd>
      </div>
      <div :class="row">
        <dt :class="term"><label :for="ids.assignee">Assignee</label></dt>
        <dd class="min-w-0">
          <FactSelect
            :id="ids.assignee"
            :model-value="ticket.assignee ?? ''"
            :disabled="disabled"
            @change="(assignee) => change({ assignee: assignee || null })"
          >
            <AssigneeLabel :name="ticket.assignee" />
            <template #options>
              <option value="">Unassigned</option>
              <option v-for="person in assigneeOptions" :key="person" :value="person">{{ person }}</option>
            </template>
          </FactSelect>
        </dd>
      </div>
      <div :class="row">
        <dt :class="term"><label :for="ids.category">Category</label></dt>
        <dd class="min-w-0">
          <FactSelect
            :id="ids.category"
            :model-value="ticket.category"
            :disabled="disabled"
            @change="(category) => change({ category })"
          >
            <span class="truncate text-body text-ink">{{ CATEGORY_LABELS[ticket.category] }}</span>
            <template #options>
              <option v-for="category in TICKET_CATEGORIES" :key="category" :value="category">
                {{ CATEGORY_LABELS[category] }}
              </option>
            </template>
          </FactSelect>
        </dd>
      </div>
    </div>

    <div class="max-sm:mt-1 max-sm:border-t max-sm:border-line max-sm:pt-1">
      <div :class="row" class="items-start py-1.5">
        <dt :class="term">Customer</dt>
        <dd class="min-w-0 text-body">
          <p v-if="ticket.customerName" class="truncate text-ink" :title="ticket.customerName">{{ ticket.customerName }}</p>
          <a
            v-if="ticket.customerEmail"
            :href="`mailto:${ticket.customerEmail}`"
            class="block truncate text-accent hover:underline"
            :title="`Email ${ticket.customerEmail}`"
          >
            {{ ticket.customerEmail }}
          </a>
          <p v-if="!ticket.customerName && !ticket.customerEmail" class="text-ink-subtle">No contact on file</p>
        </dd>
      </div>
      <div v-for="date in dates" :key="date.label" :class="row">
        <dt :class="term">{{ date.label }}</dt>
        <dd class="min-w-0 truncate text-body text-ink">
          <time :datetime="date.at" :title="date.full">{{ date.short }}</time>
          <span class="text-ink-subtle"> · {{ formatRelativeTime(date.at, now) }}</span>
        </dd>
      </div>
    </div>
  </dl>
</template>
