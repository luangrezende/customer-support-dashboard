import { onScopeDispose } from 'vue'
import { useTicketsStore } from '@/stores/tickets'

export const AUTO_REFRESH_MS = 60_000

/** Keeps the list and the overview fresh: every minute, and at once when the tab becomes visible again. */
export function useAutoRefresh(): void {
  const tickets = useTicketsStore()

  const timer = setInterval(() => void tickets.refreshIfIdle(), AUTO_REFRESH_MS)
  const onVisibility = () => {
    if (document.visibilityState === 'visible') void tickets.refreshIfIdle()
  }
  document.addEventListener('visibilitychange', onVisibility)

  onScopeDispose(() => {
    clearInterval(timer)
    document.removeEventListener('visibilitychange', onVisibility)
  })
}
