import { onScopeDispose, ref } from 'vue'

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
