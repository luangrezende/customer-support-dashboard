import { onScopeDispose, ref } from 'vue'

/**
 * Tailwind's `sm` and `lg` breakpoints (40rem, 64rem). Layout switches made in script use these so
 * they flip at the same width as the `sm:` and `lg:` classes in the templates.
 */
export const BREAKPOINT_SM = '(min-width: 40rem)'
export const BREAKPOINT_LG = '(min-width: 64rem)'

/** Tracks a CSS media query; renders the `fallback` layout where matchMedia is unavailable. */
export function useMediaQuery(query: string, fallback = true) {
  const matches = ref(fallback)
  if (typeof window === 'undefined' || !window.matchMedia) return matches

  const media = window.matchMedia(query)
  const update = () => {
    matches.value = media.matches
  }
  update()
  media.addEventListener('change', update)
  onScopeDispose(() => media.removeEventListener('change', update))
  return matches
}
