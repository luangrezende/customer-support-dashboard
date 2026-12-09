import { defineStore } from 'pinia'
import { ref } from 'vue'

export type ToastTone = 'success' | 'error' | 'info'

/** A button inside the toast, such as Undo. Using it dismisses the toast. */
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

export interface ToastOptions {
  action?: ToastAction
}

export type HoldSource = 'pointer' | 'focus'

const MAX_VISIBLE = 4
/** Errors have no entry: they stay until dismissed, so they cannot vanish unread (WCAG 2.2.1). */
const DURATION: Partial<Record<ToastTone, number>> = { success: 4000, info: 6000 }
/** A toast with an action gives time to reach it. */
const ACTION_DURATION = 10_000

interface Countdown {
  remaining: number
  startedAt: number
  handle: ReturnType<typeof setTimeout> | undefined
  holds: Set<HoldSource>
}

export const useToastStore = defineStore('toasts', () => {
  const toasts = ref<Toast[]>([])
  const countdowns = new Map<number, Countdown>()
  let nextId = 1

  function show(message: string, tone: ToastTone, options: ToastOptions = {}): void {
    const id = nextId++
    const toast: Toast = { id, tone, message, ...(options.action ? { action: options.action } : {}) }
    toasts.value = [...toasts.value, toast].slice(-MAX_VISIBLE)
    // Whatever the visible limit pushed out is gone, so its countdown must not linger.
    for (const known of [...countdowns.keys()]) {
      if (!toasts.value.some((candidate) => candidate.id === known)) stop(known)
    }
    const duration = tone === 'error' ? undefined : options.action ? ACTION_DURATION : DURATION[tone]
    if (duration !== undefined) {
      countdowns.set(id, { remaining: duration, startedAt: Date.now(), handle: undefined, holds: new Set() })
      run(id)
    }
  }

  function run(id: number): void {
    const countdown = countdowns.get(id)
    if (!countdown) return
    countdown.startedAt = Date.now()
    countdown.handle = setTimeout(() => dismiss(id), countdown.remaining)
  }

  function stop(id: number): void {
    clearTimeout(countdowns.get(id)?.handle)
    countdowns.delete(id)
  }

  /** Hovering or focusing a toast stops its countdown; it resumes with the time that was left. */
  function hold(id: number, source: HoldSource): void {
    const countdown = countdowns.get(id)
    if (!countdown) return
    const wasRunning = countdown.holds.size === 0
    countdown.holds.add(source)
    if (!wasRunning) return
    clearTimeout(countdown.handle)
    countdown.handle = undefined
    countdown.remaining = Math.max(0, countdown.remaining - (Date.now() - countdown.startedAt))
  }

  function release(id: number, source: HoldSource): void {
    const countdown = countdowns.get(id)
    if (!countdown || !countdown.holds.delete(source) || countdown.holds.size > 0) return
    run(id)
  }

  function dismiss(id: number): void {
    stop(id)
    toasts.value = toasts.value.filter((toast) => toast.id !== id)
  }

  return {
    toasts,
    dismiss,
    hold,
    release,
    success: (message: string, options?: ToastOptions) => show(message, 'success', options),
    info: (message: string, options?: ToastOptions) => show(message, 'info', options),
    error: (message: string, options?: ToastOptions) => show(message, 'error', options),
  }
})
