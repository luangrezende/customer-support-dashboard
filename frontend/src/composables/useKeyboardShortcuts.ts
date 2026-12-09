import { onBeforeUnmount, onMounted } from 'vue'

export type ShortcutMap = Partial<Record<string, (event: KeyboardEvent) => void>>

/**
 * Single-key shortcuts on the window. They stay out of the way while the user types, uses a
 * modifier, or works inside a dialog.
 */
export function useKeyboardShortcuts(shortcuts: ShortcutMap): void {
  function onKeydown(event: KeyboardEvent): void {
    if (event.defaultPrevented || event.ctrlKey || event.metaKey || event.altKey || event.isComposing) return
    const handler = shortcuts[event.key] ?? (event.key.length === 1 ? shortcuts[event.key.toLowerCase()] : undefined)
    if (!handler) return
    const target = event.target instanceof Element ? event.target : null
    if (target && isEditable(target)) return
    if (event.key === 'Enter' && target?.closest('button, a, summary')) return
    if (target?.closest('dialog')) return
    handler(event)
  }

  onMounted(() => window.addEventListener('keydown', onKeydown))
  onBeforeUnmount(() => window.removeEventListener('keydown', onKeydown))
}

function isEditable(element: Element): boolean {
  return (
    element instanceof HTMLInputElement ||
    element instanceof HTMLTextAreaElement ||
    element instanceof HTMLSelectElement ||
    (element instanceof HTMLElement && element.isContentEditable)
  )
}
