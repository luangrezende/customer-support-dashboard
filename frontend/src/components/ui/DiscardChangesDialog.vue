<script setup lang="ts">
import ConfirmDialog from './ConfirmDialog.vue'

defineProps<{ open: boolean }>()
const emit = defineEmits<{ discard: []; keepEditing: [] }>()
</script>

<template>
  <ConfirmDialog
    :open="open"
    title="Discard changes?"
    message="Your edits haven't been saved and will be lost."
    cancel-label="Keep editing"
    confirm-label="Discard changes"
    @confirm="emit('discard')"
    @cancel="emit('keepEditing')"
  />
</template>
