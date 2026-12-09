<script setup lang="ts">
import { LoaderCircle } from 'lucide-vue-next'
import { computed } from 'vue'

type Variant = 'primary' | 'secondary' | 'ghost' | 'danger'
type Size = 'sm' | 'md'

const {
  variant = 'secondary',
  size = 'md',
  type = 'button',
  loading = false,
  disabled = false,
} = defineProps<{
  variant?: Variant
  size?: Size
  type?: 'button' | 'submit'
  loading?: boolean
  disabled?: boolean
}>()

const VARIANTS: Record<Variant, string> = {
  primary: 'bg-accent text-white hover:bg-accent-hover',
  secondary: 'border border-line-strong bg-surface text-ink hover:border-ink-faint hover:bg-sunken',
  ghost: 'text-ink-muted hover:bg-sunken hover:text-ink',
  danger: 'bg-breach text-white hover:bg-breach-hover',
}

const DISABLED: Record<Variant, string> = {
  primary: 'bg-sunken text-ink-subtle',
  secondary: 'border border-line bg-sunken text-ink-subtle',
  ghost: 'text-ink-subtle',
  danger: 'bg-sunken text-ink-subtle',
}

const SIZES: Record<Size, string> = {
  sm: 'min-h-control-sm gap-1.5 px-2.5',
  md: 'min-h-control gap-2 px-3',
}

// A loading button keeps its colour (it is busy, not unavailable); only a disabled one greys out.
const tone = computed(() => (disabled && !loading ? `${DISABLED[variant]} cursor-not-allowed` : VARIANTS[variant]))
</script>

<template>
  <button
    :type="type"
    :disabled="disabled || loading"
    :aria-busy="loading || undefined"
    class="inline-flex shrink-0 items-center justify-center rounded-control text-body font-medium whitespace-nowrap aria-busy:cursor-progress"
    :class="[tone, SIZES[size]]"
  >
    <LoaderCircle v-if="loading" class="size-4 motion-safe:animate-spin" aria-hidden="true" />
    <slot />
  </button>
</template>
