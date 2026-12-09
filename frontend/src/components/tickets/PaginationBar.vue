<script setup lang="ts">
import { ChevronLeft, ChevronRight } from 'lucide-vue-next'
import { computed } from 'vue'
import BaseButton from '@/components/ui/BaseButton.vue'
import SelectMenu from '@/components/ui/SelectMenu.vue'
import { PAGE_SIZES } from '@/lib/ticketQuery'

const props = defineProps<{
  page: number
  pageSize: number
  pageCount: number
  total: number
}>()

const emit = defineEmits<{ page: [page: number]; pageSize: [size: number] }>()

const sizeOptions = PAGE_SIZES.map((value) => ({ value: String(value), label: String(value) }))
const size = computed({
  get: () => String(props.pageSize),
  set: (value: string) => emit('pageSize', Number(value)),
})

const range = computed(() => {
  if (props.total === 0) return '0'
  const first = (props.page - 1) * props.pageSize + 1
  return `${first}–${Math.min(props.page * props.pageSize, props.total)}`
})
</script>

<template>
  <nav aria-label="Pagination" class="flex flex-wrap items-center gap-3 border-t border-slate-200 px-4 py-3 text-sm text-slate-600">
    <p>
      Showing <span class="font-medium text-slate-900 tabular-nums">{{ range }}</span> of
      <span class="font-medium text-slate-900 tabular-nums">{{ total }}</span>
      {{ total === 1 ? 'ticket' : 'tickets' }}
    </p>
    <div class="flex items-center gap-2">
      <span aria-hidden="true">Per page</span>
      <SelectMenu v-model="size" label="Tickets per page" :options="sizeOptions" />
    </div>
    <div class="ml-auto flex items-center gap-2">
      <span class="tabular-nums">Page {{ page }} of {{ pageCount }}</span>
      <BaseButton size="sm" aria-label="Previous page" :disabled="page <= 1" @click="emit('page', page - 1)">
        <ChevronLeft class="size-4" aria-hidden="true" />
      </BaseButton>
      <BaseButton size="sm" aria-label="Next page" :disabled="page >= pageCount" @click="emit('page', page + 1)">
        <ChevronRight class="size-4" aria-hidden="true" />
      </BaseButton>
    </div>
  </nav>
</template>
