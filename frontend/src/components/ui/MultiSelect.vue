<script setup lang="ts" generic="T extends string">
import { computed, useId, useTemplateRef } from 'vue'
import { moveFocus, panelPosition, usePopover } from '@/composables/usePopover'
import DropdownTrigger from './DropdownTrigger.vue'

const props = defineProps<{
  label: string
  options: readonly { value: T; label: string }[]
}>()

const model = defineModel<T[]>({ required: true })

const root = useTemplateRef<HTMLElement>('root')
const trigger = useTemplateRef<InstanceType<typeof DropdownTrigger>>('trigger')
const panel = useTemplateRef<HTMLElement>('panel')
const panelId = useId()

const { open, onFocusOut, onEscape, onTriggerKeydown } = usePopover(
  root,
  () => trigger.value?.$el ?? null,
  () => panel.value?.querySelector<HTMLInputElement>('input')?.focus(),
)

/** The field name stays on the trigger so "Open" is never ambiguous; several values collapse to a count. */
const value = computed(() => {
  if (model.value.length === 0) return null
  if (model.value.length === 1) return props.options.find((option) => option.value === model.value[0])?.label
  return String(model.value.length)
})

function toggle(value: T, checked: boolean): void {
  const next = new Set(model.value)
  if (checked) next.add(value)
  else next.delete(value)
  model.value = props.options.map((option) => option.value).filter((candidate) => next.has(candidate))
}
</script>

<template>
  <div ref="root" class="relative" @keydown.esc="onEscape" @focusout="onFocusOut">
    <DropdownTrigger
      ref="trigger"
      filter
      :active="model.length > 0"
      :aria-expanded="open"
      :aria-controls="panelId"
      :aria-label="model.length ? `${label}: ${model.length} selected` : label"
      @click="open = !open"
      @keydown="onTriggerKeydown"
    >
      {{ label }}<template v-if="value">: <span class="font-medium">{{ value }}</span></template>
    </DropdownTrigger>
    <fieldset
      v-show="open"
      :id="panelId"
      ref="panel"
      class="menu-panel"
      :class="panelPosition()"
      @keydown="moveFocus(panel, $event, 'input')"
    >
      <legend class="sr-only">{{ label }}</legend>
      <label v-for="option in options" :key="option.value" class="menu-item gap-2.5">
        <input
          type="checkbox"
          class="size-4 accent-accent"
          :checked="model.includes(option.value)"
          @change="toggle(option.value, ($event.target as HTMLInputElement).checked)"
        />
        {{ option.label }}
      </label>
    </fieldset>
  </div>
</template>
