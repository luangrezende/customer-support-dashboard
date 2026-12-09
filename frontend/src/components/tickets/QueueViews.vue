<script setup lang="ts">
import { computed } from 'vue'
import { RouterLink } from 'vue-router'
import { ATTENTION_VIEW, createDefaultQuery, serializeTicketQuery } from '@/lib/ticketQuery'
import type { TicketQuery } from '@/types/query'

const props = defineProps<{
  query: TicketQuery
  attentionCount: number | null
}>()

const views = computed(() => {
  const { pageSize } = props.query
  return [
    { label: 'All tickets', count: null, active: !props.query.attention, query: { ...createDefaultQuery(), pageSize } },
    {
      label: 'Needs attention',
      count: props.attentionCount,
      active: props.query.attention,
      query: { ...createDefaultQuery(), pageSize, ...ATTENTION_VIEW },
    },
  ]
})
</script>

<template>
  <nav aria-label="Ticket views" class="border-b border-line px-3 pt-2">
    <ul class="flex gap-1">
      <li v-for="view in views" :key="view.label">
        <RouterLink
          :to="{ name: 'tickets', query: serializeTicketQuery(view.query) }"
          class="-mb-px inline-flex min-h-control items-center gap-2 border-b-2 px-3 text-body font-medium"
          :class="view.active ? 'border-accent text-accent' : 'border-transparent text-ink-muted hover:text-ink'"
          :aria-current="view.active ? 'page' : undefined"
        >
          {{ view.label }}
          <span
            v-if="view.count !== null"
            class="rounded-full px-1.5 text-label tabular-nums"
            :class="view.active ? 'bg-accent-soft text-accent' : 'bg-sunken text-ink-muted'"
          >
            {{ view.count }}
          </span>
        </RouterLink>
      </li>
    </ul>
  </nav>
</template>
