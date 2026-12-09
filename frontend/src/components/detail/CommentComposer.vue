<script setup lang="ts">
import { PenLine } from 'lucide-vue-next'
import { computed, nextTick, ref, useId, useTemplateRef, watch } from 'vue'
import { assistApi } from '@/api/assist'
import BaseButton from '@/components/ui/BaseButton.vue'
import { useAsyncTask } from '@/composables/useAsyncTask'
import type { AssistSource } from '@/types/assist'

const MAX_LENGTH = 2000
const COUNTER_FROM = 1800

const props = defineProps<{ ticketId: number; author: string; sending: boolean; disabled: boolean }>()
const body = defineModel<string>({ required: true })
const emit = defineEmits<{ submit: [] }>()

const id = useId()
const textarea = useTemplateRef<HTMLTextAreaElement>('textarea')
const canSend = computed(() => body.value.trim().length > 0 && !props.disabled)
const reply = useAsyncTask(() => assistApi.draftReply(props.ticketId))
/** Where the text in the box came from, until the box is emptied (sent or cleared). */
const draftedBy = ref<AssistSource | null>(null)

watch(body, (text) => {
  if (!text.trim()) draftedBy.value = null
})

function submit(): void {
  if (canSend.value) emit('submit')
}

async function draftReply(): Promise<void> {
  const result = await reply.run()
  if (!result) return
  body.value = body.value.trim() ? `${body.value.trimEnd()}\n\n${result.draft}` : result.draft
  draftedBy.value = result.source
  await nextTick()
  textarea.value?.focus()
}

defineExpose({ focus: () => textarea.value?.focus() })
</script>

<template>
  <form class="border-t border-line bg-surface px-5 pt-3 pb-3" @submit.prevent="submit">
    <label :for="id" class="sr-only">Add a comment</label>
    <textarea
      :id="id"
      ref="textarea"
      v-model="body"
      rows="2"
      class="form-control max-h-40 min-h-16 resize-none [field-sizing:content] max-sm:max-h-28"
      :maxlength="MAX_LENGTH"
      :aria-describedby="`${id}-hint`"
      placeholder="Reply to the customer or add an internal note"
      @keydown.enter.ctrl.exact.prevent="submit"
      @keydown.enter.meta.exact.prevent="submit"
    />
    <p v-if="draftedBy" class="mt-1.5 text-label text-ink-subtle">
      Drafted by {{ draftedBy === 'model' ? 'the language model' : 'built-in rules' }}. Review before sending.
    </p>
    <p v-if="reply.error.value" role="alert" class="mt-1.5 text-label text-breach">{{ reply.error.value }}</p>
    <div class="mt-2 flex items-center gap-3">
      <BaseButton size="sm" variant="ghost" class="-ml-2.5" :loading="reply.running.value" :disabled="disabled" @click="draftReply">
        <PenLine v-if="!reply.running.value" class="size-4" aria-hidden="true" />
        Draft reply
      </BaseButton>
      <p :id="`${id}-hint`" class="ml-auto min-w-0 truncate text-right text-label text-ink-subtle max-sm:sr-only">
        As {{ author }}
        <span v-if="body.length >= COUNTER_FROM"> · {{ MAX_LENGTH - body.length }} characters left</span>
        · <kbd class="kbd">Ctrl</kbd> <kbd class="kbd">Enter</kbd> to send
      </p>
      <BaseButton type="submit" variant="primary" size="sm" class="max-sm:ml-auto" :loading="sending" :disabled="!canSend">
        Comment
      </BaseButton>
    </div>
  </form>
</template>
