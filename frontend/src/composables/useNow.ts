import { onScopeDispose, readonly, ref } from 'vue'

const TICK_MS = 30_000
const now = ref(Date.now())
let subscribers = 0
let timer: ReturnType<typeof setInterval> | undefined

/** One shared clock for every relative time on screen, ticking only while something uses it. */
export function useNow() {
  if (subscribers++ === 0) {
    now.value = Date.now()
    timer = setInterval(() => {
      now.value = Date.now()
    }, TICK_MS)
  }
  onScopeDispose(() => {
    if (--subscribers === 0) clearInterval(timer)
  })
  return readonly(now)
}
