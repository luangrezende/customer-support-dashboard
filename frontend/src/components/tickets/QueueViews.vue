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
  <nav aria-label="Ticket views" class="border-b border-slate-200 px-3 pt-2">
    <ul class="flex gap-1">
      <li v-for="view in views" :key="view.label">
        <RouterLink
          :to="{ name: 'tickets', query: serializeTicketQuery(view.query) }"
          class="-mb-px inline-flex min-h-11 items-center gap-2 border-b-2 px-3 text-sm font-medium sm:min-h-10"
          :class="view.active ? 'border-indigo-600 text-indigo-700' : 'border-transparent text-slate-600 hover:text-slate-900'"
          :aria-current="view.active ? 'page' : undefined"
        >
          {{ view.label }}
          <span
            v-if="view.count !== null"
            class="rounded-full px-1.5 text-xs tabular-nums"
            :class="view.active ? 'bg-indigo-100 text-indigo-800' : 'bg-slate-100 text-slate-700'"
          >
            {{ view.count }}
          </span>
        </RouterLink>
      </li>
    </ul>
  </nav>
</template>
