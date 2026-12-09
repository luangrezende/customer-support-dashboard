<script setup lang="ts">
import { onMounted, onUnmounted, useTemplateRef, watch } from 'vue'

const {
  open,
  labelledby,
  variant = 'modal',
  wide = false,
  restoreFocus = true,
} = defineProps<{
  open: boolean
  labelledby: string
  variant?: 'modal' | 'drawer'
  wide?: boolean
  /** Off when the parent decides where focus lands (the drawer's row may be gone after a delete). */
  restoreFocus?: boolean
}>()

const emit = defineEmits<{ close: [] }>()

const dialog = useTemplateRef<HTMLDialogElement>('dialog')

let opener: HTMLElement | null = null

// showModal() gives focus containment, Esc handling and an inert page behind for free.
function sync(): void {
  const element = dialog.value
  if (!element) return
  if (open && !element.open) {
    opener = document.activeElement instanceof HTMLElement ? document.activeElement : null
    element.showModal()
  } else if (!open && element.open) {
    element.close()
    returnFocus()
  }
}

// Runs once the dialog is closed or removed, when the page behind is no longer inert.
function returnFocus(): void {
  if (restoreFocus && opener?.isConnected) opener.focus()
  opener = null
}

onMounted(sync)
watch(() => open, sync, { flush: 'post' })
onUnmounted(returnFocus)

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
