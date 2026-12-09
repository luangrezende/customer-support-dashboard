import { nextTick, onBeforeUnmount, ref, watch, type Ref } from 'vue'

/**
 * Open state for a trigger + panel pair: closes on an outside pointer, on focus leaving the
 * root, and on Esc (which returns focus to the trigger).
 */
export function usePopover(root: Ref<HTMLElement | null>, trigger: () => HTMLElement | null, onOpen?: () => void) {
  const open = ref(false)

  function close(returnFocus = false): void {
    if (!open.value) return
    open.value = false
    if (returnFocus) trigger()?.focus()
  }

  function onPointerDown(event: PointerEvent): void {
    if (event.target instanceof Node && !root.value?.contains(event.target)) close()
  }

  function onFocusOut(event: FocusEvent): void {
    if (event.relatedTarget instanceof Node && !root.value?.contains(event.relatedTarget)) close()
  }

  function onEscape(event: KeyboardEvent): void {
    if (!open.value) return
    event.stopPropagation()
    close(true)
  }

  watch(open, async (isOpen) => {
    if (isOpen) {
      document.addEventListener('pointerdown', onPointerDown)
      await nextTick()
      // The panel may have been closed again while the tick was pending.
      if (open.value) onOpen?.()
    } else {
      document.removeEventListener('pointerdown', onPointerDown)
    }
  })
  onBeforeUnmount(() => document.removeEventListener('pointerdown', onPointerDown))

  return { open, close, onFocusOut, onEscape }
}

/** Arrow, Home and End movement between the focusable items of an open panel. */
export function moveFocus(panel: HTMLElement | null, event: KeyboardEvent, selector: string): void {
  const items = [...(panel?.querySelectorAll<HTMLElement>(selector) ?? [])]
  if (items.length === 0) return
  const current = items.indexOf(document.activeElement as HTMLElement)
  const last = items.length - 1
  const next =
    event.key === 'ArrowDown'
      ? current >= last ? 0 : current + 1
      : event.key === 'ArrowUp'
        ? current <= 0 ? last : current - 1
        : event.key === 'Home'
          ? 0
          : event.key === 'End'
            ? last
            : null
  if (next === null) return
  event.preventDefault()
  items[next]?.focus()
}
