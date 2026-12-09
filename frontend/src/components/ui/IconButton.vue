<script setup lang="ts">
const {
  label,
  tooltip,
  size = 'md',
  variant = 'ghost',
  type = 'button',
} = defineProps<{
  /** Accessible name; also the tooltip unless `tooltip` says more (for example the shortcut). */
  label: string
  tooltip?: string
  size?: 'sm' | 'md'
  variant?: 'ghost' | 'secondary'
  type?: 'button' | 'submit'
}>()
</script>

<template>
  <button
    :type="type"
    :aria-label="label"
    :title="tooltip ?? label"
    class="inline-grid shrink-0 place-items-center rounded-control text-ink-muted hover:bg-sunken hover:text-ink disabled:cursor-not-allowed disabled:text-ink-faint disabled:hover:bg-transparent aria-expanded:bg-sunken aria-expanded:text-ink"
    :class="[
      size === 'sm' ? 'size-control-sm' : 'size-control',
      variant === 'secondary' && 'border border-control-line bg-surface',
    ]"
  >
    <slot />
  </button>
</template>
