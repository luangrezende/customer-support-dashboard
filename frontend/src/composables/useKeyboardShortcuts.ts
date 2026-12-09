import { onBeforeUnmount, onMounted } from 'vue'

export type ShortcutMap = Partial<Record<string, (event: KeyboardEvent) => void>>

export interface ShortcutOptions {
  /** Single-key shortcuts can be turned off (WCAG 2.1.4); Escape is not one of them and keeps working. */
  enabled?: () => boolean
}

/**
 * Single-key shortcuts on the window. They stay out of the way while the user types, uses a
 * modifier, or works inside a dialog.
 */
export function useKeyboardShortcuts(shortcuts: ShortcutMap, { enabled = () => true }: ShortcutOptions = {}): void {
  function onKeydown(event: KeyboardEvent): void {
    if (event.defaultPrevented || event.ctrlKey || event.metaKey || event.altKey || event.isComposing) return
    if (event.key !== 'Escape' && !enabled()) return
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

/** Inputs that take no typing: a shortcut pressed on them (Esc on a row checkbox) is meant for the page. */
const NON_TEXT_INPUTS = new Set(['checkbox', 'radio', 'button', 'submit', 'reset', 'range', 'color', 'file', 'image'])

function isEditable(element: Element): boolean {
  return (
    (element instanceof HTMLInputElement && !NON_TEXT_INPUTS.has(element.type)) ||
    element instanceof HTMLTextAreaElement ||
    element instanceof HTMLSelectElement ||
    (element instanceof HTMLElement && element.isContentEditable)
  )
}
