<script setup lang="ts">
import { useId, useTemplateRef } from 'vue'
import { moveFocus, usePopover } from '@/composables/usePopover'
import DropdownTrigger from './DropdownTrigger.vue'

defineProps<{
  label: string
  items: readonly { value: string; label: string }[]
  disabled?: boolean
}>()

const emit = defineEmits<{ select: [value: string] }>()

const root = useTemplateRef<HTMLElement>('root')
const trigger = useTemplateRef<InstanceType<typeof DropdownTrigger>>('trigger')
const panel = useTemplateRef<HTMLElement>('panel')
const menuId = useId()
const { open, close, onFocusOut, onEscape } = usePopover(
  root,
  () => trigger.value?.$el ?? null,
  () => panel.value?.querySelector<HTMLElement>('[role="menuitem"]')?.focus(),
)

/** A closed menu only opens on arrow keys; nothing is applied until an item is chosen. */
function onTriggerKeydown(event: KeyboardEvent): void {
  if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
    event.preventDefault()
    open.value = true
  }
}

function choose(value: string): void {
  close(true)
  emit('select', value)
}
</script>

<template>
  <div ref="root" class="relative" @keydown.esc="onEscape" @focusout="onFocusOut">
    <DropdownTrigger
      ref="trigger"
      :disabled="disabled"
      aria-haspopup="menu"
      :aria-expanded="open"
      :aria-controls="menuId"
      @click="open = !open"
      @keydown="onTriggerKeydown"
    >
      {{ label }}
    </DropdownTrigger>
    <div
      v-show="open"
      :id="menuId"
      ref="panel"
      role="menu"
      :aria-label="label"
      class="absolute left-0 z-20 mt-1 max-h-72 min-w-48 overflow-y-auto rounded-md border border-slate-200 bg-white p-1 shadow-lg"
      @keydown="moveFocus(panel, $event, '[role=menuitem]')"
    >
      <button
        v-for="item in items"
        :key="item.value"
        type="button"
        role="menuitem"
        tabindex="-1"
        class="flex min-h-11 w-full items-center rounded px-2.5 text-left text-sm text-slate-800 hover:bg-slate-50 focus:bg-indigo-50 sm:min-h-9"
        @click="choose(item.value)"
      >
        {{ item.label }}
      </button>
    </div>
  </div>
</template>
