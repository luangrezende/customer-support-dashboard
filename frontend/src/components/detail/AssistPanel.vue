<script setup lang="ts">
import { Check, Copy, CornerDownLeft, LoaderCircle } from 'lucide-vue-next'
import { ref } from 'vue'
import { assistApi } from '@/api/assist'
import BaseButton from '@/components/ui/BaseButton.vue'
import SourcePill from '@/components/ui/SourcePill.vue'
import { useAsyncTask } from '@/composables/useAsyncTask'

const props = defineProps<{ ticketId: number }>()
const emit = defineEmits<{ insert: [draft: string] }>()

const summary = useAsyncTask(() => assistApi.summarize(props.ticketId))
const reply = useAsyncTask(() => assistApi.draftReply(props.ticketId))
const copied = ref(false)

async function copyDraft(): Promise<void> {
  if (!reply.data.value) return
  try {
    await navigator.clipboard.writeText(reply.data.value.draft)
    copied.value = true
    setTimeout(() => (copied.value = false), 2000)
  } catch {
    reply.error.value = 'Copy is blocked by the browser. Select the text and copy it manually.'
  }
}
</script>

<template>
  <section aria-labelledby="assist-heading" class="rounded-lg border border-slate-200">
    <div class="flex flex-wrap items-center gap-2 border-b border-slate-200 px-4 py-3">
      <h3 id="assist-heading" class="mr-auto text-sm font-semibold text-slate-900">Assist</h3>
      <BaseButton size="sm" :loading="summary.running.value" @click="summary.run()">
        <LoaderCircle v-if="summary.running.value" class="size-4 motion-safe:animate-spin" aria-hidden="true" />
        {{ summary.data.value ? 'Summarize again' : 'Summarize' }}
      </BaseButton>
      <BaseButton size="sm" :loading="reply.running.value" @click="reply.run()">
        <LoaderCircle v-if="reply.running.value" class="size-4 motion-safe:animate-spin" aria-hidden="true" />
        {{ reply.data.value ? 'Draft again' : 'Draft reply' }}
      </BaseButton>
    </div>

    <div class="space-y-4 px-4 py-3 text-sm" aria-live="polite">
      <p v-if="!summary.data.value && !reply.data.value && !summary.error.value && !reply.error.value" class="text-slate-600">
        Get a short summary with a suggested next step, or a reply draft you can edit before sending.
      </p>

      <p v-if="summary.error.value" role="alert" class="text-red-700">{{ summary.error.value }}</p>
      <div v-if="summary.data.value" class="space-y-2">
        <div class="flex items-center justify-between gap-2">
          <h4 class="text-xs font-semibold tracking-wide text-slate-600 uppercase">Summary</h4>
          <SourcePill :source="summary.data.value.source" />
        </div>
        <p class="text-slate-800">{{ summary.data.value.summary }}</p>
        <p class="text-slate-800"><span class="font-medium">Next step:</span> {{ summary.data.value.nextStep }}</p>
      </div>

      <p v-if="reply.error.value" role="alert" class="text-red-700">{{ reply.error.value }}</p>
      <div v-if="reply.data.value" class="space-y-2">
        <div class="flex items-center justify-between gap-2">
          <h4 class="text-xs font-semibold tracking-wide text-slate-600 uppercase">Suggested reply</h4>
          <SourcePill :source="reply.data.value.source" />
        </div>
        <p class="rounded-md bg-slate-50 p-3 whitespace-pre-wrap text-slate-800">{{ reply.data.value.draft }}</p>
        <div class="flex gap-2">
          <BaseButton size="sm" @click="emit('insert', reply.data.value.draft)">
            <CornerDownLeft class="size-4" aria-hidden="true" />
            Insert into comment
          </BaseButton>
          <BaseButton size="sm" variant="ghost" @click="copyDraft">
            <component :is="copied ? Check : Copy" class="size-4" aria-hidden="true" />
            {{ copied ? 'Copied' : 'Copy' }}
          </BaseButton>
        </div>
      </div>
    </div>
  </section>
</template>
