<script setup lang="ts">
import { computed, useId } from 'vue'
import { lengthNotice } from '@/lib/ticketForm'

const props = defineProps<{
  label: string
  error?: string
  hint?: string
  optional?: boolean
  /** Exposed to assistive tech as required; the visible cue is the absence of "Optional". */
  required?: boolean
  /** Shows a character counter close to (and past) the limit instead of cutting the text off. */
  limit?: { value: string; max: number }
}>()

const id = useId()
const errorId = `${id}-error`
const hintId = `${id}-hint`
const countId = `${id}-count`

const count = computed(() => (props.limit ? lengthNotice(props.limit.value, props.limit.max) : null))

/** Attributes for the control in the slot, so label, hint and error stay wired up. */
const control = computed(() => ({
  id,
  'aria-required': props.required ? ('true' as const) : undefined,
  'aria-invalid': props.error ? ('true' as const) : undefined,
  'aria-describedby':
    [props.error ? errorId : null, props.hint ? hintId : null, count.value ? countId : null].filter(Boolean).join(' ') || undefined,
}))
</script>

<template>
  <div>
    <label :for="id" class="mb-1 flex items-baseline justify-between text-body font-medium text-ink">
      {{ label }}
      <span v-if="optional" class="text-label font-normal text-ink-subtle">Optional</span>
    </label>
    <slot :control="control" />
    <div v-if="error || hint || count" class="mt-1 flex justify-between gap-3 text-label">
      <p v-if="error" :id="errorId" class="text-breach">{{ error }}</p>
      <p v-else-if="hint" :id="hintId" class="text-ink-subtle">{{ hint }}</p>
      <p
        v-if="count"
        :id="countId"
        class="ml-auto shrink-0 tabular-nums"
        :class="count.over ? 'font-medium text-breach' : 'text-ink-subtle'"
      >
        {{ count.text }}
      </p>
    </div>
  </div>
</template>
