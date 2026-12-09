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
    <label :for="id" class="mb-1 flex items-baseline justify-between text-sm font-medium text-slate-800">
      {{ label }}
      <span v-if="optional" class="text-xs font-normal text-slate-500">Optional</span>
    </label>
    <slot :control="control" />
    <p v-if="error" :id="errorId" class="mt-1 text-sm text-red-700">{{ error }}</p>
    <p v-else-if="hint" :id="hintId" class="mt-1 text-xs text-slate-600">{{ hint }}</p>
  </div>
</template>
