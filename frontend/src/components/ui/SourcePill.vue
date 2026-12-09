<script setup lang="ts">
import { ListChecks, Sparkles } from 'lucide-vue-next'
import type { AssistSource } from '@/types/assist'

defineProps<{ source: AssistSource }>()
</script>

<template>
  <span
    class="inline-flex items-center gap-1 text-label text-ink-subtle"
    :title="source === 'model' ? 'Answered by the language model' : 'Answered by the built-in rules'"
  >
    <component :is="source === 'model' ? Sparkles : ListChecks" class="size-3.5 text-ink-faint" aria-hidden="true" />
    {{ source === 'model' ? 'Model' : 'Rules' }}
  </span>
</template>
