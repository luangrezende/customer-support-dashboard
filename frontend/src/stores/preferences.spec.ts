import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it } from 'vitest'
import { usePreferencesStore } from './preferences'

describe('preferences store', () => {
  beforeEach(() => {
    localStorage.clear()
    setActivePinia(createPinia())
  })

  it('starts with shortcuts on and the refresh running', () => {
    const preferences = usePreferencesStore()

    expect(preferences.shortcutsEnabled).toBe(true)
    expect(preferences.autoRefreshPaused).toBe(false)
  })

  it('remembers that shortcuts were turned off', () => {
    usePreferencesStore().setShortcutsEnabled(false)

    setActivePinia(createPinia())
    expect(usePreferencesStore().shortcutsEnabled).toBe(false)
  })

  it('turns shortcuts back on and forgets the opt-out', () => {
    const preferences = usePreferencesStore()
    preferences.setShortcutsEnabled(false)
    preferences.setShortcutsEnabled(true)

    setActivePinia(createPinia())
    expect(usePreferencesStore().shortcutsEnabled).toBe(true)
  })

  it('does not remember a paused refresh', () => {
    usePreferencesStore().setAutoRefreshPaused(true)

    setActivePinia(createPinia())
    expect(usePreferencesStore().autoRefreshPaused).toBe(false)
  })
})
