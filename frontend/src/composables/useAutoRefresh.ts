import { onScopeDispose, watch } from 'vue'
import { usePreferencesStore } from '@/stores/preferences'
import { useSessionStore } from '@/stores/session'
import { useTicketsStore } from '@/stores/tickets'

export const AUTO_REFRESH_MS = 60_000

/**
 * Keeps the list and the overview fresh: every minute, and at once when the tab becomes visible
 * again. A team that failed to load is retried on the same ticks. The user can pause it (WCAG
 * 2.2.2); resuming refreshes at once, since the numbers may have aged meanwhile.
 */
export function useAutoRefresh(): void {
  const tickets = useTicketsStore()
  const session = useSessionStore()
  const preferences = usePreferencesStore()

  function refresh(): void {
    if (preferences.autoRefreshPaused) return
    void tickets.refreshIfIdle()
    if (session.teamFailed) void session.loadTeam({ quiet: true })
  }

  const timer = setInterval(refresh, AUTO_REFRESH_MS)
  const onVisibility = () => {
    if (document.visibilityState === 'visible') refresh()
  }
  document.addEventListener('visibilitychange', onVisibility)
  const stopWatching = watch(
    () => preferences.autoRefreshPaused,
    (paused) => {
      if (!paused) refresh()
    },
  )

  onScopeDispose(() => {
    stopWatching()
    clearInterval(timer)
    document.removeEventListener('visibilitychange', onVisibility)
  })
}
