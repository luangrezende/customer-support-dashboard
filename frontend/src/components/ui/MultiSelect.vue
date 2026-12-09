<script setup lang="ts" generic="T extends string">
import { computed, useId, useTemplateRef } from 'vue'
import { moveFocus, usePopover } from '@/composables/usePopover'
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

const { open, onFocusOut, onEscape } = usePopover(
  root,
  () => trigger.value?.$el ?? null,
  () => panel.value?.querySelector<HTMLInputElement>('input')?.focus(),
)

const summary = computed(() => {
  if (model.value.length === 0) return props.label
  if (model.value.length === 1) return props.options.find((option) => option.value === model.value[0])?.label
  return `${props.label} · ${model.value.length}`
})

function toggle(value: T, checked: boolean): void {
  const next = new Set(model.value)
  if (checked) next.add(value)
  else next.delete(value)
  model.value = props.options.map((option) => option.value).filter((candidate) => next.has(candidate))
}

function onTriggerKeydown(event: KeyboardEvent): void {
  if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
    event.preventDefault()
    open.value = true
  }
}
</script>

<template>
  <div ref="root" class="relative" @keydown.esc="onEscape" @focusout="onFocusOut">
    <DropdownTrigger
      ref="trigger"
      :active="model.length > 0"
      :aria-expanded="open"
      :aria-controls="panelId"
      :aria-label="model.length ? `${label}: ${model.length} selected` : label"
      @click="open = !open"
      @keydown="onTriggerKeydown"
    >
      {{ summary }}
    </DropdownTrigger>
    <fieldset
      v-show="open"
      :id="panelId"
      ref="panel"
      class="absolute left-0 z-20 mt-1 min-w-48 rounded-md border border-slate-200 bg-white p-1 shadow-lg"
      @keydown="moveFocus(panel, $event, 'input')"
    >
      <legend class="sr-only">{{ label }}</legend>
      <label
        v-for="option in options"
        :key="option.value"
        class="flex min-h-11 cursor-pointer items-center gap-2.5 rounded px-2.5 text-sm text-slate-800 hover:bg-slate-50 has-focus-visible:bg-indigo-50 sm:min-h-9"
      >
        <input
          type="checkbox"
          class="size-4 accent-indigo-600"
          :checked="model.includes(option.value)"
          @change="toggle(option.value, ($event.target as HTMLInputElement).checked)"
        />
        {{ option.label }}
      </label>
    </fieldset>
  </div>
</template>
