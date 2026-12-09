<script setup lang="ts">
import { onMounted, useTemplateRef, watch } from 'vue'
import { SHORTCUT_SCOPE_ATTRIBUTE } from '@/composables/useKeyboardShortcuts'

const {
  open,
  labelledby,
  variant = 'modal',
  wide = false,
  keepShortcuts = false,
} = defineProps<{
  open: boolean
  labelledby: string
  variant?: 'modal' | 'drawer'
  wide?: boolean
  /** Let page shortcuts (j/k, n) keep working while this dialog is open. */
  keepShortcuts?: boolean
}>()

const emit = defineEmits<{ close: [] }>()

const dialog = useTemplateRef<HTMLDialogElement>('dialog')

// showModal() gives focus containment, Esc handling and an inert page behind for free.
function sync(): void {
  const element = dialog.value
  if (!element) return
  if (open && !element.open) element.showModal()
  else if (!open && element.open) element.close()
}

onMounted(sync)
watch(() => open, sync, { flush: 'post' })

/** The parent owns `open`; Esc only asks to close so unsaved work can intercept it. */
function onCancel(event: Event): void {
  event.preventDefault()
  emit('close')
}

function onClick(event: MouseEvent): void {
  if (event.target === dialog.value) emit('close')
}
</script>

<template>
  <dialog
    ref="dialog"
    :aria-labelledby="labelledby"
    v-bind="keepShortcuts ? { [SHORTCUT_SCOPE_ATTRIBUTE]: '' } : {}"
    class="bg-transparent p-0 text-slate-900"
    :class="
      variant === 'drawer'
        ? 'm-0 ml-auto h-dvh max-h-none w-full max-w-none sm:max-w-2xl'
        : ['m-auto max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)]', wide ? 'max-w-2xl' : 'max-w-lg']
    "
    @cancel="onCancel"
    @click="onClick"
  >
    <div
      v-if="open"
      class="bg-white"
      :class="
        variant === 'drawer'
          ? 'flex h-full flex-col border-l border-slate-200 shadow-xl'
          : 'max-h-[calc(100dvh-2rem)] overflow-y-auto rounded-lg border border-slate-200 shadow-xl'
      "
    >
      <slot />
    </div>
  </dialog>
</template>
