<script setup lang="ts" generic="T extends string">
import { ChevronDown } from 'lucide-vue-next'
import { nextTick } from 'vue'

defineProps<{ id: string; disabled?: boolean }>()
const model = defineModel<T>({ required: true })
const emit = defineEmits<{ change: [value: T] }>()

async function onChange(event: Event): Promise<void> {
  const select = event.target as HTMLSelectElement
  emit('change', select.value as T)
  // A refused change leaves the model as it was; the select must not keep showing the new choice.
  await nextTick()
  if (select.value !== model.value) select.value = model.value
}
</script>

<!--
  A native select laid transparently over the rendered value: the value keeps its glyph (status
  icon, priority bars, avatar) while keyboard, screen reader and mobile pickers get the real control.
-->
<template>
  <div
    class="group relative -mx-2 flex min-h-control-sm items-center gap-2 rounded-control border border-transparent px-2 has-[select:enabled]:hover:border-line has-[select:focus-visible]:border-accent has-[select:focus-visible]:outline-2 has-[select:focus-visible]:outline-accent"
  >
    <span class="pointer-events-none flex min-w-0 flex-1 items-center">
      <slot />
    </span>
    <ChevronDown
      class="pointer-events-none size-3.5 shrink-0 text-ink-faint opacity-0 group-has-[select:enabled]:group-hover:opacity-100 group-has-[select:focus-visible]:opacity-100 pointer-coarse:opacity-100"
      aria-hidden="true"
    />
    <select
      :id="id"
      :value="model"
      :disabled="disabled"
      class="absolute inset-0 size-full cursor-pointer appearance-none opacity-0 disabled:cursor-progress"
      @change="onChange"
    >
      <slot name="options" />
    </select>
  </div>
</template>
