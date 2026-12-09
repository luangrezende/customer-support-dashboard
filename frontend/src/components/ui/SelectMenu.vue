<script setup lang="ts" generic="T extends string">
import { Check } from 'lucide-vue-next'
import { computed, useId, useTemplateRef } from 'vue'
import { moveFocus, usePopover } from '@/composables/usePopover'
import DropdownTrigger from './DropdownTrigger.vue'

const props = defineProps<{
  /** Accessible name; the trigger shows the selected option. */
  label: string
  options: readonly { value: T; label: string }[]
  /** Highlights the trigger when the value narrows the list. */
  active?: boolean
}>()

const model = defineModel<T>({ required: true })

const root = useTemplateRef<HTMLElement>('root')
const trigger = useTemplateRef<InstanceType<typeof DropdownTrigger>>('trigger')
const panel = useTemplateRef<HTMLElement>('panel')
const listId = useId()

const selected = computed(() => props.options.find((option) => option.value === model.value))

const { open, close, onFocusOut, onEscape } = usePopover(
  root,
  () => trigger.value?.$el ?? null,
  () =>
    (
      panel.value?.querySelector<HTMLElement>('[aria-selected="true"]') ??
      panel.value?.querySelector<HTMLElement>('[role="option"]')
    )?.focus(),
)

/** Unlike a native select, arrows on the closed control open the list instead of changing the value. */
function onTriggerKeydown(event: KeyboardEvent): void {
  if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
    event.preventDefault()
    open.value = true
  }
}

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
      aria-haspopup="listbox"
      :aria-expanded="open"
      :aria-controls="listId"
      :aria-label="`${label}: ${selected?.label ?? ''}`"
      @click="open = !open"
      @keydown="onTriggerKeydown"
    >
      {{ selected?.label ?? label }}
    </DropdownTrigger>
    <ul
      v-show="open"
      :id="listId"
      ref="panel"
      role="listbox"
      :aria-label="label"
      class="absolute left-0 z-20 mt-1 max-h-72 min-w-full overflow-y-auto rounded-md border border-slate-200 bg-white p-1 shadow-lg sm:min-w-48"
      @keydown="moveFocus(panel, $event, '[role=option]')"
    >
      <li
        v-for="option in options"
        :key="option.value"
        role="option"
        tabindex="-1"
        :aria-selected="option.value === model"
        class="flex min-h-11 cursor-pointer items-center justify-between gap-3 rounded px-2.5 text-sm whitespace-nowrap text-slate-800 hover:bg-slate-50 focus:bg-indigo-50 sm:min-h-9"
        @click="choose(option.value)"
        @keydown.enter.prevent="choose(option.value)"
        @keydown.space.prevent="choose(option.value)"
      >
        {{ option.label }}
        <Check v-if="option.value === model" class="size-4 text-indigo-700" aria-hidden="true" />
      </li>
    </ul>
  </div>
</template>
