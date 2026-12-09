import { onScopeDispose } from 'vue'
import { useSessionStore } from '@/stores/session'
import { useTicketsStore } from '@/stores/tickets'

export const AUTO_REFRESH_MS = 60_000

/** Keeps the list and the overview fresh: every minute, and at once when the tab becomes visible again. A team that failed to load is retried on the same ticks. */
export function useAutoRefresh(): void {
  const tickets = useTicketsStore()
  const session = useSessionStore()

  function refresh(): void {
    void tickets.refreshIfIdle()
    if (session.teamFailed) void session.loadTeam({ quiet: true })
  }

  const timer = setInterval(refresh, AUTO_REFRESH_MS)
  const onVisibility = () => {
    if (document.visibilityState === 'visible') refresh()
  }
  document.addEventListener('visibilitychange', onVisibility)

  onScopeDispose(() => {
    clearInterval(timer)
    document.removeEventListener('visibilitychange', onVisibility)
  })
}
