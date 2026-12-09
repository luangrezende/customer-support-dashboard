<script setup lang="ts">
import { CircleAlert, CircleCheck, Info, X } from 'lucide-vue-next'
import { storeToRefs } from 'pinia'
import { useToastStore } from '@/stores/toasts'

const store = useToastStore()
const { toasts } = storeToRefs(store)

const TONES = {
  success: { icon: CircleCheck, className: 'text-emerald-700' },
  info: { icon: Info, className: 'text-sky-700' },
  error: { icon: CircleAlert, className: 'text-red-700' },
}
</script>

<template>
  <section
    aria-label="Notifications"
    class="pointer-events-none fixed inset-x-0 bottom-0 z-50 flex justify-center p-4 sm:justify-end"
  >
    <ol aria-live="polite" aria-relevant="additions" class="flex w-full max-w-sm flex-col gap-2">
      <li
        v-for="toast in toasts"
        :key="toast.id"
        :role="toast.tone === 'error' ? 'alert' : 'status'"
        class="pointer-events-auto flex items-start gap-3 rounded-lg border border-slate-200 bg-white p-3 text-sm text-slate-800 shadow-lg"
      >
        <component :is="TONES[toast.tone].icon" class="mt-0.5 size-4 shrink-0" :class="TONES[toast.tone].className" aria-hidden="true" />
        <p class="flex-1">{{ toast.message }}</p>
        <button
          v-if="toast.action"
          type="button"
          class="-my-1 min-h-8 shrink-0 rounded px-2 text-sm font-semibold text-indigo-700 hover:bg-indigo-50"
          @click="store.runAction(toast)"
        >
          {{ toast.action.label }}
        </button>
        <button
          type="button"
          class="-m-1 grid size-8 shrink-0 place-items-center rounded text-slate-500 hover:bg-slate-100 hover:text-slate-800"
          aria-label="Dismiss notification"
          @click="store.dismiss(toast.id)"
        >
          <X class="size-4" aria-hidden="true" />
        </button>
      </li>
    </ol>
  </section>
</template>
