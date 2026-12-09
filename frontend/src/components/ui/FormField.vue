<script setup lang="ts">
import { computed, useId } from 'vue'

const props = defineProps<{
  label: string
  error?: string
  hint?: string
  optional?: boolean
}>()

const id = useId()
const errorId = `${id}-error`
const hintId = `${id}-hint`

/** Attributes for the control in the slot, so label, hint and error stay wired up. */
const control = computed(() => ({
  id,
  'aria-invalid': props.error ? ('true' as const) : undefined,
  'aria-describedby': [props.error ? errorId : null, props.hint ? hintId : null].filter(Boolean).join(' ') || undefined,
}))
</script>

<template>
  <div>
    <label :for="id" class="mb-1 flex items-baseline justify-between text-body font-medium text-ink">
      {{ label }}
      <span v-if="optional" class="text-label font-normal text-ink-subtle">Optional</span>
    </label>
    <slot :control="control" />
    <p v-if="error" :id="errorId" class="mt-1 text-label text-breach">{{ error }}</p>
    <p v-else-if="hint" :id="hintId" class="mt-1 text-label text-ink-subtle">{{ hint }}</p>
  </div>
</template>
