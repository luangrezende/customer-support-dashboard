<script setup lang="ts">
import { X } from 'lucide-vue-next'

type Tone = 'neutral' | 'accent' | 'breach' | 'risk'

const {
  tone = 'neutral',
  removable = false,
  removeLabel,
} = defineProps<{
  tone?: Tone
  /** Renders the whole chip as a button that emits `remove`. */
  removable?: boolean
  /** Accessible name of the remove button, e.g. "Remove filter: Created today". */
  removeLabel?: string
}>()

const emit = defineEmits<{ remove: [] }>()

const TONES: Record<Tone, string> = {
  neutral: 'border-line bg-sunken text-ink-muted',
  accent: 'border-accent-line bg-accent-soft text-accent',
  breach: 'border-breach/20 bg-breach-soft text-breach',
  risk: 'border-risk-fill/30 bg-risk-soft text-risk',
}
</script>

<template>
  <button
    v-if="removable"
    type="button"
    class="inline-flex min-h-control-sm items-center gap-1 rounded-full border pr-1.5 pl-2.5 text-label font-medium hover:border-accent"
    :class="TONES[tone]"
    :aria-label="removeLabel"
    @click="emit('remove')"
  >
    <slot />
    <X class="size-3.5 opacity-80" aria-hidden="true" />
  </button>
  <span
    v-else
    class="inline-flex h-5 items-center gap-1 rounded-full border px-2 text-label font-medium whitespace-nowrap"
    :class="TONES[tone]"
  >
    <slot />
  </span>
</template>
