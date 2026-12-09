<script setup lang="ts">
import { computed } from 'vue'
import AssigneeLabel from '@/components/ui/AssigneeLabel.vue'
import { buildActivity, describeEvent } from '@/lib/activity'
import { formatDateTime, formatRelativeTime } from '@/lib/format'
import type { Comment, TicketEvent } from '@/types/ticket'

const props = defineProps<{
  comments: Comment[]
  history: TicketEvent[]
  now: number
}>()

const items = computed(() => buildActivity(props.comments, props.history))
</script>

<template>
  <ol class="space-y-3">
    <li v-for="item in items" :key="item.key">
      <article v-if="item.type === 'comment'" class="rounded-lg border border-slate-200 bg-white p-3">
        <header class="flex items-center justify-between gap-2">
          <AssigneeLabel :name="item.comment.author" />
          <time class="text-xs text-slate-600" :datetime="item.at" :title="formatDateTime(item.at)">
            {{ formatRelativeTime(item.at, now) }}
          </time>
        </header>
        <p class="mt-2 text-sm whitespace-pre-wrap text-slate-800">{{ item.comment.body }}</p>
      </article>
      <p v-else class="flex items-baseline gap-2 pl-1 text-sm text-slate-600">
        <span class="mt-1.5 size-1.5 shrink-0 self-start rounded-full bg-slate-400" aria-hidden="true" />
        <span class="flex-1">
          <span class="font-medium text-slate-800">{{ item.event.actor }}</span>
          {{ describeEvent(item.event) }}
        </span>
        <time class="shrink-0 text-xs" :datetime="item.at" :title="formatDateTime(item.at)">
          {{ formatRelativeTime(item.at, now) }}
        </time>
      </p>
    </li>
  </ol>
</template>
