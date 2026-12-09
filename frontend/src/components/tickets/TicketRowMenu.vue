<script setup lang="ts">
import { Ellipsis } from 'lucide-vue-next'
import MenuButton, { type MenuItem } from '@/components/ui/MenuButton.vue'
import { ticketNumber } from '@/lib/ticketMeta'

export type RowAction = 'open' | 'edit' | 'delete'

defineProps<{ id: number }>()

const emit = defineEmits<{ action: [action: RowAction] }>()

const ITEMS: readonly MenuItem<RowAction>[] = [
  { value: 'open', label: 'Open' },
  { value: 'edit', label: 'Edit' },
  { value: 'delete', label: 'Delete…', danger: true },
]
</script>

<template>
  <MenuButton
    :label="`Actions for ticket ${ticketNumber(id)}`"
    :icon="Ellipsis"
    :items="ITEMS"
    align="end"
    @select="(action) => emit('action', action)"
  />
</template>
