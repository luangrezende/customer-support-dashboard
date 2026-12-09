<script setup lang="ts">
import { ListChecks, Sparkles } from 'lucide-vue-next'
import type { AssistSource } from '@/types/assist'

defineProps<{ source: AssistSource }>()
</script>

<template>
  <span
    v-if="source === 'model'"
    class="inline-flex items-center gap-1 rounded-full bg-indigo-50 px-2 py-0.5 text-xs font-medium text-indigo-800"
    title="Answered by the language model"
  >
    <Sparkles class="size-3.5" aria-hidden="true" />
    Model
  </span>
  <span
    v-else
    class="inline-flex items-center gap-1 rounded-full bg-slate-100 px-2 py-0.5 text-xs font-medium text-slate-700"
    title="Answered by the built-in rules"
  >
    <ListChecks class="size-3.5" aria-hidden="true" />
    Rules
  </span>
</template>
