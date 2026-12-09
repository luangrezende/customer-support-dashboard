<script setup lang="ts">
import { CircleAlert, CircleCheck, Info, X } from 'lucide-vue-next'
import { storeToRefs } from 'pinia'
import { nextTick, ref, watch } from 'vue'
import BaseButton from '@/components/ui/BaseButton.vue'
import IconButton from '@/components/ui/IconButton.vue'
import { useToastStore, type Toast } from '@/stores/toasts'

const store = useToastStore()
const { toasts } = storeToRefs(store)

function runAction(toast: Toast): void {
  store.dismiss(toast.id)
  toast.action?.run()
}

const TONES = {
  success: { icon: CircleCheck, className: 'text-ok' },
  info: { icon: Info, className: 'text-accent' },
  error: { icon: CircleAlert, className: 'text-breach' },
}

/*
 * Announcements go through two always-mounted live regions holding only the message, so a toast is
 * read once (not again as a list item, not with its Dismiss button) and errors interrupt.
 */
const polite = ref('')
const assertive = ref('')
let announced = 0

watch(toasts, async (list: Toast[]) => {
  const fresh = list.filter((toast) => toast.id > announced)
  if (fresh.length === 0) return
  announced = Math.max(...fresh.map((toast) => toast.id))
  const errors = fresh.filter((toast) => toast.tone === 'error').map((toast) => toast.message)
  const others = fresh.filter((toast) => toast.tone !== 'error').map((toast) => toast.message)
  // Clearing first makes a repeated message count as a change.
  if (errors.length) assertive.value = ''
  if (others.length) polite.value = ''
  await nextTick()
  if (errors.length) assertive.value = errors.join(' ')
  if (others.length) polite.value = others.join(' ')
})
</script>

<template>
  <section
    aria-label="Notifications"
    class="pointer-events-none fixed inset-x-0 bottom-0 z-50 flex justify-center p-4 sm:justify-end"
  >
    <p class="sr-only" role="status">{{ polite }}</p>
    <p class="sr-only" role="alert">{{ assertive }}</p>
    <ol class="flex w-full max-w-sm flex-col gap-2">
      <li
        v-for="toast in toasts"
        :key="toast.id"
        :data-tone="toast.tone"
        class="pointer-events-auto flex items-center gap-2.5 rounded-panel border border-line bg-surface py-1 pr-1 pl-3 text-body text-ink shadow-overlay"
        @pointerenter="store.hold(toast.id, 'pointer')"
        @pointerleave="store.release(toast.id, 'pointer')"
        @focusin="store.hold(toast.id, 'focus')"
        @focusout="store.release(toast.id, 'focus')"
      >
        <component :is="TONES[toast.tone].icon" class="size-4 shrink-0" :class="TONES[toast.tone].className" aria-hidden="true" />
        <p class="flex-1 py-2">{{ toast.message }}</p>
        <BaseButton v-if="toast.action" size="sm" variant="ghost" @click="runAction(toast)">{{ toast.action.label }}</BaseButton>
        <IconButton label="Dismiss notification" tooltip="Dismiss" @click="store.dismiss(toast.id)">
          <X class="size-4" aria-hidden="true" />
        </IconButton>
      </li>
    </ol>
  </section>
</template>
