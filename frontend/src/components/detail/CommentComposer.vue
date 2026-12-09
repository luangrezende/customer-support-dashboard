<script setup lang="ts">
import { Send } from 'lucide-vue-next'
import { computed, useId, useTemplateRef } from 'vue'
import BaseButton from '@/components/ui/BaseButton.vue'

const MAX_LENGTH = 2000
const COUNTER_FROM = 1800

const props = defineProps<{ author: string; sending: boolean; disabled: boolean }>()
const body = defineModel<string>({ required: true })
const emit = defineEmits<{ submit: [] }>()

const id = useId()
const textarea = useTemplateRef<HTMLTextAreaElement>('textarea')
const canSend = computed(() => body.value.trim().length > 0 && !props.disabled)

function submit(): void {
  if (canSend.value) emit('submit')
}

defineExpose({ focus: () => textarea.value?.focus() })
</script>

<template>
  <form class="space-y-2" @submit.prevent="submit">
    <label :for="id" class="text-sm font-medium text-slate-800">Add a comment</label>
    <textarea
      :id="id"
      ref="textarea"
      v-model="body"
      rows="3"
      class="form-control"
      :maxlength="MAX_LENGTH"
      :aria-describedby="`${id}-hint`"
      placeholder="Write an update or a reply"
      @keydown.enter.ctrl.exact.prevent="submit"
      @keydown.enter.meta.exact.prevent="submit"
    />
    <div class="flex items-center justify-between gap-3">
      <p :id="`${id}-hint`" class="text-xs text-slate-600">
        As {{ author }} ·
        <kbd class="kbd">Ctrl</kbd> + <kbd class="kbd">Enter</kbd> to send
        <span v-if="body.length >= COUNTER_FROM"> · {{ MAX_LENGTH - body.length }} characters left</span>
      </p>
      <BaseButton type="submit" variant="primary" size="sm" :loading="sending" :disabled="!canSend">
        <Send class="size-4" aria-hidden="true" />
        Comment
      </BaseButton>
    </div>
  </form>
</template>
