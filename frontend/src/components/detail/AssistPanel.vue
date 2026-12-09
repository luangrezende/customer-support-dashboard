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
  <section aria-labelledby="assist-heading" class="rounded-panel border border-line">
    <div class="flex flex-wrap items-center gap-2 border-b border-line px-4 py-3">
      <h3 id="assist-heading" class="mr-auto text-body font-semibold text-ink">Assist</h3>
      <BaseButton size="sm" :loading="summary.running.value" @click="summary.run()">
        <LoaderCircle v-if="summary.running.value" class="size-4 motion-safe:animate-spin" aria-hidden="true" />
        {{ summary.data.value ? 'Summarize again' : 'Summarize' }}
      </BaseButton>
      <BaseButton size="sm" :loading="reply.running.value" @click="reply.run()">
        <LoaderCircle v-if="reply.running.value" class="size-4 motion-safe:animate-spin" aria-hidden="true" />
        {{ reply.data.value ? 'Draft again' : 'Draft reply' }}
      </BaseButton>
    </div>

    <div class="space-y-4 px-4 py-3 text-body" aria-live="polite">
      <p v-if="!summary.data.value && !reply.data.value && !summary.error.value && !reply.error.value" class="text-ink-muted">
        Get a short summary with a suggested next step, or a reply draft you can edit before sending.
      </p>

      <p v-if="summary.error.value" role="alert" class="text-breach">{{ summary.error.value }}</p>
      <div v-if="summary.data.value" class="space-y-2">
        <div class="flex items-center justify-between gap-2">
          <h4 class="text-label font-semibold tracking-wide text-ink-muted uppercase">Summary</h4>
          <SourcePill :source="summary.data.value.source" />
        </div>
        <p class="text-ink">{{ summary.data.value.summary }}</p>
        <p class="text-ink"><span class="font-medium">Next step:</span> {{ summary.data.value.nextStep }}</p>
      </div>

      <p v-if="reply.error.value" role="alert" class="text-breach">{{ reply.error.value }}</p>
      <div v-if="reply.data.value" class="space-y-2">
        <div class="flex items-center justify-between gap-2">
          <h4 class="text-label font-semibold tracking-wide text-ink-muted uppercase">Suggested reply</h4>
          <SourcePill :source="reply.data.value.source" />
        </div>
        <p class="rounded-control bg-sunken p-3 whitespace-pre-wrap text-ink">{{ reply.data.value.draft }}</p>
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
