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
      <article v-if="item.type === 'comment'" class="rounded-panel border border-line bg-surface p-3">
        <header class="flex items-center justify-between gap-2">
          <AssigneeLabel :name="item.comment.author" />
          <time class="text-label text-ink-muted" :datetime="item.at" :title="formatDateTime(item.at)">
            {{ formatRelativeTime(item.at, now) }}
          </time>
        </header>
        <p class="mt-2 text-body whitespace-pre-wrap text-ink">{{ item.comment.body }}</p>
      </article>
      <p v-else class="flex items-baseline gap-2 pl-1 text-body text-ink-muted">
        <span class="mt-1.5 size-1.5 shrink-0 self-start rounded-full bg-ink-faint" aria-hidden="true" />
        <span class="flex-1">
          <span class="font-medium text-ink">{{ item.event.actor }}</span>
          {{ describeEvent(item.event) }}
        </span>
        <time class="shrink-0 text-label" :datetime="item.at" :title="formatDateTime(item.at)">
          {{ formatRelativeTime(item.at, now) }}
        </time>
      </p>
    </li>
  </ol>
</template>
