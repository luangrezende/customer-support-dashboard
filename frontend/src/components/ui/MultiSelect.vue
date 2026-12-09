<script setup lang="ts" generic="T extends string">
import { ChevronDown } from 'lucide-vue-next'
import { computed, nextTick, onBeforeUnmount, ref, useId, useTemplateRef, watch } from 'vue'

const props = defineProps<{
  label: string
  options: readonly { value: T; label: string }[]
}>()

const model = defineModel<T[]>({ required: true })

const open = ref(false)
const root = useTemplateRef<HTMLElement>('root')
const trigger = useTemplateRef<HTMLButtonElement>('trigger')
const panelId = useId()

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

function close(returnFocus: boolean): void {
  open.value = false
  if (returnFocus) trigger.value?.focus()
}

function onPointerDown(event: PointerEvent): void {
  if (event.target instanceof Node && !root.value?.contains(event.target)) close(false)
}

watch(open, async (isOpen) => {
  if (isOpen) {
    document.addEventListener('pointerdown', onPointerDown)
    await nextTick()
    root.value?.querySelector<HTMLInputElement>('input')?.focus()
  } else {
    document.removeEventListener('pointerdown', onPointerDown)
  }
})
onBeforeUnmount(() => document.removeEventListener('pointerdown', onPointerDown))

function onFocusOut(event: FocusEvent): void {
  if (open.value && event.relatedTarget instanceof Node && !root.value?.contains(event.relatedTarget)) close(false)
}
</script>

<template>
  <div ref="root" class="relative" @keydown.esc.stop="close(true)" @focusout="onFocusOut">
    <button
      ref="trigger"
      type="button"
      class="inline-flex min-h-11 w-full items-center justify-between gap-2 rounded-md border bg-white px-3 text-sm sm:min-h-9 sm:w-auto"
      :class="model.length ? 'border-indigo-300 text-indigo-800' : 'border-slate-300 text-slate-800'"
      :aria-expanded="open"
      :aria-controls="panelId"
      :aria-label="model.length ? `${label}: ${model.length} selected` : label"
      @click="open = !open"
    >
      <span class="truncate">{{ summary }}</span>
      <ChevronDown class="size-4 shrink-0 text-slate-500" aria-hidden="true" />
    </button>
    <fieldset
      v-show="open"
      :id="panelId"
      class="absolute left-0 z-20 mt-1 min-w-48 rounded-md border border-slate-200 bg-white p-1 shadow-lg"
    >
      <legend class="sr-only">{{ label }}</legend>
      <label
        v-for="option in options"
        :key="option.value"
        class="flex min-h-11 cursor-pointer items-center gap-2.5 rounded px-2.5 text-sm text-slate-800 hover:bg-slate-50 sm:min-h-9"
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
