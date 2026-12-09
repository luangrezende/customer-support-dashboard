<script setup lang="ts">
import { useId } from 'vue'
import AppDialog from './AppDialog.vue'
import BaseButton from './BaseButton.vue'

defineProps<{
  open: boolean
  title: string
  message: string
  confirmLabel: string
  cancelLabel?: string
  busy?: boolean
}>()

const emit = defineEmits<{ confirm: []; cancel: [] }>()
const titleId = useId()
</script>

<template>
  <AppDialog :open="open" :labelledby="titleId" @close="emit('cancel')">
    <div class="p-5">
      <h2 :id="titleId" class="text-base font-semibold text-slate-900">{{ title }}</h2>
      <p class="mt-2 text-sm text-slate-600">{{ message }}</p>
      <div class="mt-6 flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
        <BaseButton autofocus @click="emit('cancel')">{{ cancelLabel ?? 'Cancel' }}</BaseButton>
        <BaseButton variant="danger" :loading="busy" @click="emit('confirm')">{{ confirmLabel }}</BaseButton>
      </div>
    </div>
  </AppDialog>
</template>
