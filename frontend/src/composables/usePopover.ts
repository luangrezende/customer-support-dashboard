import { computed, nextTick, onBeforeUnmount, ref, watch, type Ref } from 'vue'

/**
 * Open state for a trigger + panel pair: closes on an outside pointer, on focus leaving the
 * root, and on Esc (which returns focus to the trigger). Panels carry tabindex="-1" so a press on
 * their plain text keeps focus inside the root instead of moving it to a focusable ancestor.
 */
export function usePopover(
  root: Ref<HTMLElement | null>,
  trigger: () => HTMLElement | null,
  onOpen?: () => void | Promise<void>,
) {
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
      if (open.value) void onOpen?.()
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

/** Space kept between a panel and the edge of the screen. */
const EDGE = 8
/** The `mt-1` / `mb-1` gap between the trigger and the panel. */
const GAP = 4
/** Below this a scrolling panel is too short to use, so it keeps its own height and the page scrolls. */
const MIN_PANEL_HEIGHT = 120

interface Box {
  top: number
  bottom: number
  left: number
  right: number
}

export interface PanelFit {
  placement: PopoverPlacement
  align: PopoverAlign
  /** Sideways nudge in px when the panel fits against neither edge of its trigger. */
  shift: number
  /** Height cap in px when the side it opens on is shorter than the panel; null keeps the CSS limit. */
  maxHeight: number | null
}

/**
 * Where a panel goes so it stays on screen: it opens on the side of the trigger with room for it
 * (or the roomier side), lines up with whichever edge of the trigger keeps it inside the screen,
 * and is nudged sideways only when neither edge does, as on a phone with a wide panel.
 */
export function fitPanel(
  trigger: Box,
  panel: { width: number; height: number },
  viewport: { width: number; height: number },
  preferred: { placement: PopoverPlacement; align: PopoverAlign },
): PanelFit {
  const below = viewport.height - EDGE - trigger.bottom - GAP
  const above = trigger.top - EDGE - GAP
  let placement = preferred.placement
  if (placement === 'bottom' && panel.height > below && above > below) placement = 'top'
  else if (placement === 'top' && panel.height > above && below > above) placement = 'bottom'
  const room = placement === 'bottom' ? below : above
  const maxHeight = panel.height > room && room >= MIN_PANEL_HEIGHT ? Math.floor(room) : null

  const leftWhen = (align: PopoverAlign) => (align === 'start' ? trigger.left : trigger.right - panel.width)
  const fits = (align: PopoverAlign) =>
    leftWhen(align) >= EDGE && leftWhen(align) + panel.width <= viewport.width - EDGE
  const other: PopoverAlign = preferred.align === 'start' ? 'end' : 'start'
  const align = !fits(preferred.align) && fits(other) ? other : preferred.align

  const left = leftWhen(align)
  let shift = 0
  if (left + panel.width > viewport.width - EDGE) shift = viewport.width - EDGE - (left + panel.width)
  if (left + shift < EDGE) shift = EDGE - left
  return { placement, align, shift: Math.round(shift), maxHeight }
}

/**
 * Keeps an open panel on screen. `place()` measures the panel where it prefers to sit and applies
 * what `fitPanel` decides; call it from the popover's open callback (the panel is visible by then),
 * before focus moves into the panel, so focusing never scrolls the page towards an off-screen spot.
 * Closing puts the preferred spot back for the next opening.
 */
export function useFittedPanel(
  open: Ref<boolean>,
  anchor: () => HTMLElement | null,
  panel: Ref<HTMLElement | null>,
  preferred: () => { placement?: PopoverPlacement; align?: PopoverAlign } = () => ({}),
) {
  const wanted = () => ({ placement: preferred().placement ?? 'bottom', align: preferred().align ?? 'start' })
  const fit = ref<PanelFit>({ ...wanted(), shift: 0, maxHeight: null })

  watch(open, (isOpen) => {
    if (!isOpen) fit.value = { ...wanted(), shift: 0, maxHeight: null }
  })

  /** Resolves to whether the panel is still open, so the caller only moves focus into an open panel. */
  async function place(): Promise<boolean> {
    const trigger = anchor()
    const element = panel.value
    if (!trigger || !element) return open.value
    const size = element.getBoundingClientRect()
    fit.value = fitPanel(
      trigger.getBoundingClientRect(),
      { width: size.width, height: size.height },
      { width: document.documentElement.clientWidth, height: window.innerHeight },
      wanted(),
    )
    await nextTick()
    return open.value
  }

  const positionClass = computed(() => panelPosition(fit.value.placement, fit.value.align))
  const positionStyle = computed(() => ({
    translate: fit.value.shift ? `${fit.value.shift}px 0` : undefined,
    maxHeight: fit.value.maxHeight === null ? undefined : `${fit.value.maxHeight}px`,
  }))
  return { positionClass, positionStyle, place }
}
