<script setup lang="ts">
import { useId } from 'vue'
import AppDialog from './AppDialog.vue'
import BaseButton from './BaseButton.vue'

defineProps<{
  open: boolean
  /** Names the object: "Delete ticket #1062?". */
  title: string
  /** States the consequence, including whether it can be undone. */
  message: string
  /** Names the effect: "Delete ticket", never "OK". */
  confirmLabel: string
  cancelLabel?: string
  busy?: boolean
}>()

const emit = defineEmits<{ confirm: []; cancel: [] }>()
const titleId = useId()
</script>

<template>
  <AppDialog :open="open" :labelledby="titleId" narrow @close="emit('cancel')">
    <div class="p-5">
      <h2 :id="titleId" class="text-title font-semibold text-ink">{{ title }}</h2>
      <p class="mt-1.5 text-body text-ink-muted">{{ message }}</p>
      <div class="mt-5 flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
        <!-- The safe choice takes focus, so a stray Enter never destroys anything. -->
        <BaseButton autofocus @click="emit('cancel')">{{ cancelLabel ?? 'Cancel' }}</BaseButton>
        <BaseButton variant="danger" :loading="busy" @click="emit('confirm')">{{ confirmLabel }}</BaseButton>
      </div>
    </div>
  </AppDialog>
</template>
