import { onScopeDispose, watch } from 'vue'
import { useTicketsStore } from '@/stores/tickets'

/** Pauses the periodic list refresh while `active` is true, e.g. a dialog is open or a form has unsaved input. */
export function useRefreshHold(active: () => boolean): void {
  const tickets = useTicketsStore()
  let release: (() => void) | null = null

  watch(
    active,
    (on) => {
      if (on) {
        release ??= tickets.holdRefresh()
      } else {
        release?.()
        release = null
      }
    },
    { immediate: true },
  )
  onScopeDispose(() => release?.())
}
