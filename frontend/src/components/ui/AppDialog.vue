<script setup lang="ts">
import { computed, onMounted, onUnmounted, useTemplateRef, watch } from 'vue'

const {
  open,
  labelledby,
  variant = 'modal',
  wide = false,
  narrow = false,
  restoreFocus = true,
} = defineProps<{
  open: boolean
  labelledby: string
  variant?: 'modal' | 'drawer'
  wide?: boolean
  /** Confirmations: a short question and two buttons. */
  narrow?: boolean
  /** Off when the parent decides where focus lands (the drawer's row may be gone after a delete). */
  restoreFocus?: boolean
}>()

const emit = defineEmits<{ close: [] }>()

/** Below sm a form dialog takes the whole screen, with its header and actions pinned; confirmations stay small. */
const sheet = computed(() => variant === 'modal' && !narrow)

const dialog = useTemplateRef<HTMLDialogElement>('dialog')

let opener: HTMLElement | null = null

// showModal() gives focus containment, Esc handling and an inert page behind for free.
function sync(): void {
  const element = dialog.value
  if (!element) return
  if (open && !element.open) {
    opener = document.activeElement instanceof HTMLElement ? document.activeElement : null
    element.showModal()
    focusTitle(element)
  } else if (!open && element.open) {
    element.close()
    returnFocus()
  }
}

/**
 * Landing on the title reads the dialog's name first and keeps the first button (often Close)
 * from looking pre-selected. An explicit `autofocus` in the content still wins.
 */
function focusTitle(element: HTMLDialogElement): void {
  if (element.querySelector('[autofocus]')) return
  const title = document.getElementById(labelledby)
  if (!title || !element.contains(title)) return
  if (!title.hasAttribute('tabindex')) title.setAttribute('tabindex', '-1')
  title.focus()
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

/**
 * Only a press that starts and ends on the backdrop closes. A drag that starts on the content (selecting
 * text) and is released over the backdrop also produces a click on the dialog, and must not close it.
 */
let pressedOnBackdrop = false

function onPointerDown(event: PointerEvent): void {
  pressedOnBackdrop = event.target === dialog.value
}

function onClick(event: MouseEvent): void {
  if (event.target === dialog.value && pressedOnBackdrop) emit('close')
  pressedOnBackdrop = false
}
</script>

<template>
  <dialog
    ref="dialog"
    :aria-labelledby="labelledby"
    class="bg-transparent p-0 text-ink"
    :class="
      variant === 'drawer'
        ? 'm-0 ml-auto h-dvh max-h-none w-full max-w-none sm:max-w-2xl'
        : [
            'm-auto max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)]',
            wide ? 'max-w-2xl' : narrow ? 'max-w-md' : 'max-w-lg',
            sheet && 'max-sm:m-0 max-sm:h-dvh max-sm:max-h-none max-sm:w-full max-sm:max-w-none',
          ]
    "
    @cancel="onCancel"
    @pointerdown="onPointerDown"
    @click="onClick"
  >
    <div
      v-if="open"
      class="bg-surface"
      :class="
        variant === 'drawer'
          ? 'flex h-full flex-col border-l border-line shadow-overlay'
          : [
              'flex max-h-[calc(100dvh-2rem)] flex-col overflow-y-auto overscroll-contain rounded-panel border border-line shadow-overlay',
              sheet && 'max-sm:h-full max-sm:max-h-none max-sm:rounded-none max-sm:border-0',
            ]
      "
    >
      <slot />
    </div>
  </dialog>
</template>
