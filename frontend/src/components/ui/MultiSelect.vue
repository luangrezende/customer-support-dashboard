<script setup lang="ts" generic="T extends string">
import { computed, useId, useTemplateRef } from 'vue'
import { moveFocus, useFittedPanel, usePopover } from '@/composables/usePopover'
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
  async () => {
    if (await place()) panel.value?.querySelector<HTMLInputElement>('input')?.focus()
  },
)
const { positionClass, positionStyle, place } = useFittedPanel(open, () => root.value, panel)

const NAMED_VALUES = 2

/** The field name stays on the trigger so "Open" is never ambiguous; one or two values are named, more collapse to a count. */
const value = computed(() => {
  if (model.value.length === 0) return null
  if (model.value.length > NAMED_VALUES) return String(model.value.length)
  return model.value.map((selected) => props.options.find((option) => option.value === selected)?.label ?? selected).join(', ')
})
const counted = computed(() => model.value.length > NAMED_VALUES)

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
      @click="open = !open"
      @keydown="onTriggerKeydown"
    >
      {{ label }}<template v-if="value">: <span class="font-medium">{{ value }}</span><span v-if="counted" class="sr-only"> selected</span></template>
    </DropdownTrigger>
    <!--
      tabindex="-1": pressing on an option's words (not focusable) would otherwise send focus to the
      nearest focusable ancestor outside the panel, which closes it before the click can tick the box.
    -->
    <fieldset
      v-show="open"
      :id="panelId"
      ref="panel"
      tabindex="-1"
      class="menu-panel"
      :class="positionClass"
      :style="positionStyle"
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
