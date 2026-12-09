<script setup lang="ts" generic="T extends string">
import type { Component } from 'vue'
import { useId, useTemplateRef } from 'vue'
import { moveFocus, useFittedPanel, usePopover, type PopoverAlign, type PopoverPlacement } from '@/composables/usePopover'
import DropdownTrigger from './DropdownTrigger.vue'
import IconButton from './IconButton.vue'

export interface MenuItem<V extends string = string> {
  value: V
  label: string
  /** Destructive items are drawn in the breach colour and set apart by a separator. */
  danger?: boolean
}

const {
  label,
  items,
  disabled = false,
  icon,
  placement = 'bottom',
  align = 'start',
  triggerClass,
} = defineProps<{
  /** Accessible name of the trigger and the menu; shown on the trigger unless `icon` is set. */
  label: string
  items: readonly MenuItem<T>[]
  disabled?: boolean
  /** Renders an icon-only trigger (an IconButton named `label`) instead of a text dropdown. */
  icon?: Component
  placement?: PopoverPlacement
  align?: PopoverAlign
  triggerClass?: string
}>()

const emit = defineEmits<{ select: [value: T] }>()

const root = useTemplateRef<HTMLElement>('root')
const trigger = useTemplateRef<{ $el: HTMLElement }>('trigger')
const panel = useTemplateRef<HTMLElement>('panel')
const menuId = useId()
const { open, close, onFocusOut, onEscape, onTriggerKeydown } = usePopover(
  root,
  () => trigger.value?.$el ?? null,
  async () => {
    if (await place()) panel.value?.querySelector<HTMLElement>('[role="menuitem"]')?.focus()
  },
)
const { positionClass, positionStyle, place } = useFittedPanel(open, () => root.value, panel, () => ({ placement, align }))

function choose(value: T): void {
  close(true)
  emit('select', value)
}
</script>

<template>
  <div ref="root" class="relative" @keydown.esc="onEscape" @focusout="onFocusOut">
    <IconButton
      v-if="icon"
      ref="trigger"
      :label="label"
      :disabled="disabled"
      :class="triggerClass"
      aria-haspopup="menu"
      :aria-expanded="open"
      :aria-controls="menuId"
      @click.stop="open = !open"
      @keydown="onTriggerKeydown"
    >
      <component :is="icon" class="size-4" aria-hidden="true" />
    </IconButton>
    <DropdownTrigger
      v-else
      ref="trigger"
      :disabled="disabled"
      :class="triggerClass"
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
      tabindex="-1"
      role="menu"
      :aria-label="label"
      class="menu-panel"
      :class="positionClass"
      :style="positionStyle"
      @click.stop
      @keydown="moveFocus(panel, $event, '[role=menuitem]')"
    >
      <template v-for="(item, index) in items" :key="item.value">
        <div v-if="item.danger && index > 0" class="menu-separator" role="separator" />
        <button
          type="button"
          role="menuitem"
          tabindex="-1"
          class="menu-item"
          :class="{ 'text-breach': item.danger }"
          @click="choose(item.value)"
        >
          {{ item.label }}
        </button>
      </template>
    </div>
  </div>
</template>
