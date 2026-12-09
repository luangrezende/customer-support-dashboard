<script setup lang="ts">
import { ChevronDown } from 'lucide-vue-next'

defineProps<{
  /** The value narrows the list: accent-soft fill so active filters read at a glance. */
  active?: boolean
  /** Filter look: a dashed outline while empty, so an unused filter recedes. */
  filter?: boolean
}>()
</script>

<template>
  <button
    type="button"
    class="inline-flex min-h-control w-full items-center justify-between gap-1.5 rounded-control border px-2.5 text-body whitespace-nowrap disabled:cursor-not-allowed disabled:border-line disabled:bg-sunken disabled:text-ink-subtle aria-expanded:border-ink-faint sm:w-auto"
    :class="
      active
        ? 'border-accent-line bg-accent-soft text-ink hover:border-accent'
        : filter
          ? 'border-dashed border-line-strong text-ink-muted hover:border-ink-faint hover:bg-surface hover:text-ink'
          : 'border-line-strong bg-surface text-ink hover:border-ink-faint'
    "
  >
    <span class="min-w-0 overflow-hidden text-ellipsis"><slot /></span>
    <ChevronDown class="size-3.5 shrink-0 text-ink-faint" aria-hidden="true" />
  </button>
</template>
