<script setup lang="ts">
import { ChevronDown } from 'lucide-vue-next'

defineProps<{ active?: boolean }>()
</script>

<template>
  <button
    type="button"
    class="inline-flex min-h-11 w-full items-center justify-between gap-2 rounded-md border bg-white px-3 text-sm whitespace-nowrap hover:bg-slate-50 disabled:cursor-not-allowed disabled:text-slate-400 sm:min-h-9 sm:w-auto"
    :class="active ? 'border-indigo-300 text-indigo-800' : 'border-slate-300 text-slate-800'"
  >
    <span class="min-w-0 overflow-hidden text-ellipsis"><slot /></span>
    <ChevronDown class="size-4 shrink-0 text-slate-500" aria-hidden="true" />
  </button>
</template>
