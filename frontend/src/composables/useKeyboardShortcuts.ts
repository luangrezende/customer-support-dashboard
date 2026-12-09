import { onBeforeUnmount, onMounted } from 'vue'

export type ShortcutMap = Partial<Record<string, (event: KeyboardEvent) => void>>

/** Dialogs that keep page shortcuts alive (the ticket drawer) opt in with this attribute. */
export const SHORTCUT_SCOPE_ATTRIBUTE = 'data-shortcuts'

/**
 * Single-key shortcuts on the window. They stay out of the way while the user types, uses a
 * modifier, or works inside a modal dialog that did not opt in.
 */
export function useKeyboardShortcuts(shortcuts: ShortcutMap): void {
  function onKeydown(event: KeyboardEvent): void {
    if (event.defaultPrevented || event.ctrlKey || event.metaKey || event.altKey || event.isComposing) return
    const handler = shortcuts[event.key]
    if (!handler) return
    const target = event.target instanceof Element ? event.target : null
    if (target && isEditable(target)) return
    if (event.key === 'Enter' && target?.closest('button, a, summary')) return
    const dialog = target?.closest('dialog')
    if (dialog && !dialog.hasAttribute(SHORTCUT_SCOPE_ATTRIBUTE)) return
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
