<script setup lang="ts" generic="T extends string">
import { Check } from 'lucide-vue-next'
import { computed, useId, useTemplateRef } from 'vue'
import { moveFocus, useFittedPanel, usePopover, type PopoverAlign, type PopoverPlacement } from '@/composables/usePopover'
import DropdownTrigger from './DropdownTrigger.vue'

const props = defineProps<{
  /** Accessible name; the trigger shows the selected option. */
  label: string
  options: readonly { value: T; label: string }[]
  /** Highlights the trigger when the value narrows the list. */
  active?: boolean
  /** Filter look: shows "Label" while inactive and "Label: Value" once it narrows the list. */
  filter?: boolean
  placement?: PopoverPlacement
  align?: PopoverAlign
}>()

const model = defineModel<T>({ required: true })

const root = useTemplateRef<HTMLElement>('root')
const trigger = useTemplateRef<InstanceType<typeof DropdownTrigger>>('trigger')
const panel = useTemplateRef<HTMLElement>('panel')
const listId = useId()

const selected = computed(() => props.options.find((option) => option.value === model.value))

const { open, close, onFocusOut, onEscape, onTriggerKeydown } = usePopover(
  root,
  () => trigger.value?.$el ?? null,
  async () => {
    if (!(await place())) return
    ;(
      panel.value?.querySelector<HTMLElement>('[aria-selected="true"]') ??
      panel.value?.querySelector<HTMLElement>('[role="option"]')
    )?.focus()
  },
)
const { positionClass, positionStyle, place } = useFittedPanel(open, () => root.value, panel, () => ({
  placement: props.placement,
  align: props.align,
}))

function choose(value: T): void {
  close(true)
  if (value !== model.value) model.value = value
}
</script>

<template>
  <div ref="root" class="relative" @keydown.esc="onEscape" @focusout="onFocusOut">
    <DropdownTrigger
      ref="trigger"
      :active="active"
      :filter="filter"
      aria-haspopup="listbox"
      :aria-expanded="open"
      :aria-controls="listId"
      :aria-label="`${label}: ${selected?.label ?? ''}`"
      @click="open = !open"
      @keydown="onTriggerKeydown"
    >
      <template v-if="filter">
        {{ label }}<template v-if="active">: <span class="font-medium">{{ selected?.label }}</span></template>
      </template>
      <template v-else>{{ selected?.label ?? label }}</template>
    </DropdownTrigger>
    <ul
      v-show="open"
      :id="listId"
      ref="panel"
      tabindex="-1"
      role="listbox"
      :aria-label="label"
      class="menu-panel min-w-full sm:min-w-48"
      :class="positionClass"
      :style="positionStyle"
      @keydown="moveFocus(panel, $event, '[role=option]')"
    >
      <li
        v-for="option in options"
        :key="option.value"
        role="option"
        tabindex="-1"
        :aria-selected="option.value === model"
        class="menu-item justify-between gap-3"
        @click="choose(option.value)"
        @keydown.enter.prevent="choose(option.value)"
        @keydown.space.prevent="choose(option.value)"
      >
        {{ option.label }}
        <Check v-if="option.value === model" class="size-4 text-accent" aria-hidden="true" />
      </li>
    </ul>
  </div>
</template>
