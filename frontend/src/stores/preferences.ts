import { defineStore } from 'pinia'
import { ref } from 'vue'

const SHORTCUTS_KEY = 'supportdesk.shortcuts'

/**
 * Settings that let people opt out of behaviour that moves or acts on its own: single-key
 * shortcuts (WCAG 2.1.4, remembered) and the periodic refresh (WCAG 2.2.2, for this visit only,
 * so a pause can never leave the numbers stale in a later session).
 */
export const usePreferencesStore = defineStore('preferences', () => {
  const shortcutsEnabled = ref(readShortcuts())
  const autoRefreshPaused = ref(false)

  function setShortcutsEnabled(enabled: boolean): void {
    shortcutsEnabled.value = enabled
    try {
      if (enabled) localStorage.removeItem(SHORTCUTS_KEY)
      else localStorage.setItem(SHORTCUTS_KEY, 'off')
    } catch {
      // Storage can be unavailable; the choice then lasts for this tab only.
    }
  }

  function setAutoRefreshPaused(paused: boolean): void {
    autoRefreshPaused.value = paused
  }

  return { shortcutsEnabled, autoRefreshPaused, setShortcutsEnabled, setAutoRefreshPaused }
})

function readShortcuts(): boolean {
  try {
    return localStorage.getItem(SHORTCUTS_KEY) !== 'off'
  } catch {
    return true
  }
}
