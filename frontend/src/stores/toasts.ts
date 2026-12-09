import { defineStore } from 'pinia'
import { ref } from 'vue'

export type ToastTone = 'success' | 'error' | 'info'

export interface ToastAction {
  label: string
  run: () => void
}

export interface Toast {
  id: number
  tone: ToastTone
  message: string
  action?: ToastAction
}

const MAX_VISIBLE = 4
const DURATION: Record<ToastTone, number> = { success: 4000, info: 6000, error: 8000 }
// Long enough to read the message and reach the button.
const ACTION_DURATION = 10000

export const useToastStore = defineStore('toasts', () => {
  const toasts = ref<Toast[]>([])
  const timers = new Map<number, ReturnType<typeof setTimeout>>()
  let nextId = 1

  function show(message: string, tone: ToastTone, action?: ToastAction): void {
    const id = nextId++
    toasts.value = [...toasts.value, { id, tone, message, action }].slice(-MAX_VISIBLE)
    timers.set(
      id,
      setTimeout(() => dismiss(id), action ? ACTION_DURATION : DURATION[tone]),
    )
  }

  function dismiss(id: number): void {
    clearTimeout(timers.get(id))
    timers.delete(id)
    toasts.value = toasts.value.filter((toast) => toast.id !== id)
  }

  function runAction(toast: Toast): void {
    dismiss(toast.id)
    toast.action?.run()
  }

  return {
    toasts,
    dismiss,
    runAction,
    success: (message: string, action?: ToastAction) => show(message, 'success', action),
    info: (message: string) => show(message, 'info'),
    error: (message: string) => show(message, 'error'),
  }
})
