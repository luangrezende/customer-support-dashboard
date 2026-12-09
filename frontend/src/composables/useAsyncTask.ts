import { ref, shallowRef } from 'vue'
import { userMessage } from '@/api/http'

/** Tracks one on-demand request: its result, a readable error and whether it is running. */
export function useAsyncTask<T, Args extends unknown[]>(task: (...args: Args) => Promise<T>) {
  const data = shallowRef<T | null>(null)
  const error = ref<string | null>(null)
  const running = ref(false)
  let latest = 0

  async function run(...args: Args): Promise<T | null> {
    const call = ++latest
    running.value = true
    error.value = null
    try {
      const result = await task(...args)
      if (call === latest) data.value = result
      return result
    } catch (caught) {
      if (call === latest) error.value = userMessage(caught)
      return null
    } finally {
      if (call === latest) running.value = false
    }
  }

  function reset(): void {
    latest++
    data.value = null
    error.value = null
    running.value = false
  }

  return { data, error, running, run, reset }
}
