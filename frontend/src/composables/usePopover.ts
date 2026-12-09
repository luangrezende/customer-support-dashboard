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

  /** Arrows on a closed trigger open the panel instead of changing anything; a choice is only made inside it. */
  function onTriggerKeydown(event: KeyboardEvent): void {
    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault()
      open.value = true
    }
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

  return { open, close, onFocusOut, onEscape, onTriggerKeydown }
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

export type PopoverPlacement = 'bottom' | 'top'
export type PopoverAlign = 'start' | 'end'

/** Position classes for a `.menu-panel` inside a `relative` root. */
export function panelPosition(placement: PopoverPlacement = 'bottom', align: PopoverAlign = 'start'): string {
  return [
    'absolute',
    placement === 'top' ? 'bottom-full mb-1' : 'top-full mt-1',
    align === 'end' ? 'right-0' : 'left-0',
  ].join(' ')
}
