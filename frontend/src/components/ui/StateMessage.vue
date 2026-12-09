<script setup lang="ts">
import type { Component } from 'vue'

defineProps<{
  icon: Component
  title: string
  description?: string
  tone?: 'neutral' | 'error'
}>()
</script>

<template>
  <div class="flex flex-col items-center px-6 py-14 text-center" :role="tone === 'error' ? 'alert' : undefined">
    <span
      class="grid size-11 place-items-center rounded-full"
      :class="tone === 'error' ? 'bg-red-50 text-red-700' : 'bg-slate-100 text-slate-600'"
      aria-hidden="true"
    >
      <component :is="icon" class="size-5" />
    </span>
    <p class="mt-4 text-sm font-semibold text-slate-900">{{ title }}</p>
    <p v-if="description" class="mt-1 max-w-sm text-sm text-slate-600">{{ description }}</p>
    <div v-if="$slots.default" class="mt-5 flex gap-2">
      <slot />
    </div>
  </div>
</template>
