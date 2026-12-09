import { defineStore } from 'pinia'
import { ref } from 'vue'

export type ToastTone = 'success' | 'error' | 'info'

export interface Toast {
  id: number
  tone: ToastTone
  message: string
}

const MAX_VISIBLE = 4
const DURATION: Record<ToastTone, number> = { success: 4000, info: 6000, error: 8000 }

export const useToastStore = defineStore('toasts', () => {
  const toasts = ref<Toast[]>([])
  const timers = new Map<number, ReturnType<typeof setTimeout>>()
  let nextId = 1

  function show(message: string, tone: ToastTone): void {
    const id = nextId++
    toasts.value = [...toasts.value, { id, tone, message }].slice(-MAX_VISIBLE)
    timers.set(
      id,
      setTimeout(() => dismiss(id), DURATION[tone]),
    )
  }

  function dismiss(id: number): void {
    clearTimeout(timers.get(id))
    timers.delete(id)
    toasts.value = toasts.value.filter((toast) => toast.id !== id)
  }

  return {
    toasts,
    dismiss,
    success: (message: string) => show(message, 'success'),
    info: (message: string) => show(message, 'info'),
    error: (message: string) => show(message, 'error'),
  }
})
