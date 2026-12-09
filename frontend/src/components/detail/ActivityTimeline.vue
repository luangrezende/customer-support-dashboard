<script setup lang="ts">
import { computed } from 'vue'
import Chip from '@/components/ui/Chip.vue'
import UserAvatar from '@/components/ui/UserAvatar.vue'
import { buildActivity, describeEvent, isCustomerAuthor } from '@/lib/activity'
import { formatDateTime, formatRelativeTime } from '@/lib/format'
import type { Comment, TicketEvent } from '@/types/ticket'

const props = defineProps<{
  comments: Comment[]
  history: TicketEvent[]
  customer: { customerName: string | null; customerEmail: string | null }
  now: number
}>()

const items = computed(() => buildActivity(props.comments, props.history))
</script>

<template>
  <ol class="relative space-y-4">
    <li v-for="item in items" :key="item.key">
      <article v-if="item.type === 'comment'" :aria-label="`Comment by ${item.comment.author}`">
        <header class="flex items-center gap-2">
          <UserAvatar :name="item.comment.author" />
          <span class="truncate text-body font-medium text-ink" :title="item.comment.author">{{ item.comment.author }}</span>
          <Chip v-if="isCustomerAuthor(item.comment.author, customer)">Customer</Chip>
          <time
            class="ml-auto shrink-0 text-label whitespace-nowrap text-ink-subtle"
            :datetime="item.at"
            :title="formatDateTime(item.at)"
          >
            {{ formatRelativeTime(item.at, now) }}
          </time>
        </header>
        <p
          class="mt-1.5 ml-8 text-body whitespace-pre-wrap text-ink [overflow-wrap:anywhere]"
          :class="isCustomerAuthor(item.comment.author, customer) && 'rounded-panel bg-sunken p-3'"
        >
          {{ item.comment.body }}
        </p>
      </article>
      <p v-else class="flex items-baseline gap-2 text-label text-ink-subtle">
        <span class="grid w-6 shrink-0 place-items-center self-center" aria-hidden="true">
          <span class="size-1.5 rounded-full bg-line-strong" />
        </span>
        <span class="min-w-0 flex-1">
          <span class="font-medium text-ink-muted">{{ item.event.actor }}</span>
          {{ describeEvent(item.event) }}
        </span>
        <time class="shrink-0 whitespace-nowrap" :datetime="item.at" :title="formatDateTime(item.at)">
          {{ formatRelativeTime(item.at, now) }}
        </time>
      </p>
    </li>
  </ol>
</template>
