<script setup lang="ts">
import type { Component } from 'vue'

defineProps<{
  icon: Component
  title: string
  description?: string
  tone?: 'neutral' | 'error' | 'ok'
}>()

const ICON_TONES = { neutral: 'text-ink-faint', error: 'text-breach', ok: 'text-ok' } as const
</script>

<template>
  <div class="flex flex-col items-center px-6 py-12 text-center" :role="tone === 'error' ? 'alert' : undefined">
    <component :is="icon" class="size-6" :class="ICON_TONES[tone ?? 'neutral']" stroke-width="1.75" aria-hidden="true" />
    <p class="mt-3 text-title font-semibold text-ink">{{ title }}</p>
    <p v-if="description" class="mt-1 max-w-sm text-body text-ink-muted">{{ description }}</p>
    <div v-if="$slots.default" class="mt-4 flex gap-2">
      <slot />
    </div>
  </div>
</template>
