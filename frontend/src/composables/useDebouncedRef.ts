import { onScopeDispose, ref, watch, type Ref } from 'vue'

/** A ref that follows `source` once it has been stable for `delay` ms. */
export function useDebouncedRef<T>(source: Ref<T>, delay: number): Readonly<Ref<T>> {
  const debounced = ref(source.value) as Ref<T>
  let timer: ReturnType<typeof setTimeout> | undefined

  watch(source, (value) => {
    clearTimeout(timer)
    timer = setTimeout(() => {
      debounced.value = value
    }, delay)
  })
  onScopeDispose(() => clearTimeout(timer))

  return debounced
}
