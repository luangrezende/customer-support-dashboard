<script setup lang="ts">
import { Check, Minus } from 'lucide-vue-next'

defineOptions({ inheritAttrs: false })

const { label, hideLabel = false, indeterminate = false } = defineProps<{
  label: string
  /** Keeps the label for assistive tech only, for checkboxes whose meaning is clear from the layout. */
  hideLabel?: boolean
  indeterminate?: boolean
}>()

const model = defineModel<boolean>({ default: false })
</script>

<template>
  <!-- The label is the touch target: 44 px where fingers are likely, compact otherwise. -->
  <label
    class="inline-flex cursor-pointer items-center gap-2 text-body text-ink has-disabled:cursor-not-allowed"
    :class="hideLabel ? 'size-control-sm justify-center' : 'min-h-control-sm'"
  >
    <span class="relative inline-grid size-4 shrink-0 place-items-center">
      <input
        v-bind="$attrs"
        v-model="model"
        type="checkbox"
        :indeterminate="indeterminate"
        :aria-label="hideLabel ? label : undefined"
        class="peer size-4 cursor-[inherit] appearance-none rounded-[0.25rem] border border-control-line bg-surface hover:border-ink-subtle checked:border-accent checked:bg-accent indeterminate:border-accent indeterminate:bg-accent disabled:border-line disabled:bg-sunken"
      />
      <Minus
        v-if="indeterminate"
        class="pointer-events-none absolute size-3 text-white"
        stroke-width="3"
        aria-hidden="true"
      />
      <Check
        v-else
        class="pointer-events-none absolute hidden size-3 text-white peer-checked:block"
        stroke-width="3"
        aria-hidden="true"
      />
    </span>
    <span v-if="!hideLabel">{{ label }}</span>
  </label>
</template>
