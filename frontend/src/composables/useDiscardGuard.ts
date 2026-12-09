import { ref } from 'vue'

/**
 * Runs a closing action straight away when nothing changed, otherwise holds it until the user
 * confirms that the draft may be thrown away.
 */
export function useDiscardGuard(isDirty: () => boolean) {
  const confirming = ref(false)
  let pending: (() => void) | null = null

  function request(action: () => void): void {
    if (!isDirty()) {
      action()
      return
    }
    pending = action
    confirming.value = true
  }

  function discard(): void {
    const action = pending
    pending = null
    confirming.value = false
    action?.()
  }

  function keepEditing(): void {
    pending = null
    confirming.value = false
  }

  return { confirming, request, discard, keepEditing }
}
