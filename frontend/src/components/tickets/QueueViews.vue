<script setup lang="ts">
import { computed } from 'vue'
import { RouterLink } from 'vue-router'
import { ATTENTION_VIEW, createDefaultQuery, ticketsLocation } from '@/lib/ticketQuery'
import type { TicketQuery } from '@/types/query'

const props = defineProps<{
  query: TicketQuery
  attentionCount: number | null
}>()

// Switching views starts from that view's own sort; only the page size carries over.
const views = computed(() => {
  const { pageSize } = props.query
  return [
    { label: 'All tickets', count: null, urgent: false, active: !props.query.attention, query: { ...createDefaultQuery(), pageSize } },
    {
      label: 'Needs attention',
      count: props.attentionCount,
      urgent: (props.attentionCount ?? 0) > 0,
      active: props.query.attention,
      query: { ...createDefaultQuery(), pageSize, ...ATTENTION_VIEW },
    },
  ]
})
</script>

<template>
  <nav aria-label="Ticket views" class="border-b border-line px-2">
    <ul class="flex gap-1">
      <li v-for="view in views" :key="view.label">
        <RouterLink
          :to="ticketsLocation(view.query)"
          class="-mb-px inline-flex min-h-control items-center gap-2 border-b-2 px-2.5 text-body font-medium"
          :class="view.active ? 'border-accent text-ink' : 'border-transparent text-ink-muted hover:border-line-strong hover:text-ink'"
          :aria-current="view.active ? 'page' : undefined"
        >
          {{ view.label }}
          <span
            v-if="view.count !== null"
            class="min-w-5 rounded-full px-1.5 text-center text-label font-semibold tabular-nums"
            :class="view.urgent ? 'bg-breach-soft text-breach' : 'bg-sunken text-ink-muted'"
          >
            {{ view.count }}
          </span>
        </RouterLink>
      </li>
    </ul>
  </nav>
</template>
