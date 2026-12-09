<script setup lang="ts">
import { CircleAlert, Info, TriangleAlert } from 'lucide-vue-next'

type Tone = 'danger' | 'warning' | 'info'

const { tone = 'info' } = defineProps<{ tone?: Tone }>()

const TONES: Record<Tone, { icon: typeof Info; box: string; iconClass: string }> = {
  danger: { icon: CircleAlert, box: 'border-breach/25 bg-breach-soft', iconClass: 'text-breach' },
  warning: { icon: TriangleAlert, box: 'border-risk-fill/35 bg-risk-soft', iconClass: 'text-risk' },
  info: { icon: Info, box: 'border-accent-line bg-accent-soft', iconClass: 'text-accent' },
}
</script>

<template>
  <div
    :role="tone === 'info' ? undefined : 'alert'"
    class="flex flex-wrap items-start gap-x-2.5 gap-y-2 rounded-control border px-3 py-2.5 text-body text-ink"
    :class="TONES[tone].box"
  >
    <component :is="TONES[tone].icon" class="mt-0.5 size-4 shrink-0" :class="TONES[tone].iconClass" aria-hidden="true" />
    <div class="min-w-0 flex-1 basis-48"><slot /></div>
    <div v-if="$slots.action" class="-my-1 ml-auto flex shrink-0 items-center gap-2">
      <slot name="action" />
    </div>
  </div>
</template>
