<script setup lang="ts">
import { ArrowDownWideNarrow, ArrowUpNarrowWide, FilterX, Search, X } from 'lucide-vue-next'
import { computed, ref, useTemplateRef, watch } from 'vue'
import BaseButton from '@/components/ui/BaseButton.vue'
import MultiSelect from '@/components/ui/MultiSelect.vue'
import { useDebouncedRef } from '@/composables/useDebouncedRef'
import type { FilterPatch } from '@/composables/useTicketRouting'
import { formatDay } from '@/lib/format'
import { CATEGORY_LABELS, PRIORITY_META, SLA_META, SORT_LABELS, STATUS_META } from '@/lib/ticketMeta'
import {
  DATE_KEYS,
  SLA_STATES,
  SORT_FIELDS,
  TICKET_CATEGORIES,
  TICKET_PRIORITIES,
  TICKET_STATUSES,
  UNASSIGNED,
} from '@/lib/ticketQuery'
import type { SortField, TicketQuery } from '@/types/query'

const SEARCH_DEBOUNCE_MS = 300

const props = defineProps<{
  query: TicketQuery
  team: string[]
  filtersActive: boolean
}>()

const emit = defineEmits<{
  update: [patch: FilterPatch, options?: { replace: boolean }]
  clear: []
}>()

const statusOptions = TICKET_STATUSES.map((value) => ({ value, label: STATUS_META[value].label }))
const priorityOptions = TICKET_PRIORITIES.map((value) => ({ value, label: PRIORITY_META[value].label }))
const categoryOptions = TICKET_CATEGORIES.map((value) => ({ value, label: CATEGORY_LABELS[value] }))
const slaOptions = SLA_STATES.map((value) => ({ value, label: SLA_META[value].label }))

const search = ref(props.query.q)
const debouncedSearch = useDebouncedRef(search, SEARCH_DEBOUNCE_MS)
const searchInput = useTemplateRef<HTMLInputElement>('searchInput')

// Typing replaces the history entry instead of adding one per pause.
watch(debouncedSearch, (q) => {
  if (q.trim() !== props.query.q) emit('update', { q: q.trim() }, { replace: true })
})
watch(
  () => props.query.q,
  (q) => {
    if (q !== search.value.trim()) search.value = q
  },
)

function multi<K extends 'status' | 'priority' | 'category' | 'sla'>(key: K) {
  return computed({
    get: () => props.query[key],
    set: (value: TicketQuery[K]) => emit('update', { [key]: value }),
  })
}

const status = multi('status')
const priority = multi('priority')
const category = multi('category')
const sla = multi('sla')

const DATE_LABELS: Record<(typeof DATE_KEYS)[number], string> = {
  createdFrom: 'Created from',
  createdTo: 'Created until',
  resolvedFrom: 'Resolved from',
  resolvedTo: 'Resolved until',
}

const dateChips = computed(() =>
  DATE_KEYS.flatMap((key) => {
    const day = props.query[key]
    return day ? [{ key, label: `${DATE_LABELS[key]} ${formatDay(day)}` }] : []
  }),
)

function onAssignee(event: Event): void {
  const value = (event.target as HTMLSelectElement).value
  emit('update', { assignee: value || null })
}

function onSort(event: Event): void {
  emit('update', { sort: (event.target as HTMLSelectElement).value as SortField })
}

function toggleDirection(): void {
  emit('update', { dir: props.query.dir === 'asc' ? 'desc' : 'asc' })
}

function onSearchEscape(): void {
  if (search.value) search.value = ''
  else searchInput.value?.blur()
}

defineExpose({
  focusSearch: () => {
    searchInput.value?.focus()
    searchInput.value?.select()
  },
})
</script>

<template>
  <div class="flex flex-col gap-2 border-b border-slate-200 p-3 lg:flex-row lg:flex-wrap lg:items-center" role="search">
    <div class="relative lg:w-72">
      <label for="ticket-search" class="sr-only">Search tickets</label>
      <Search class="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-slate-500" aria-hidden="true" />
      <input
        id="ticket-search"
        ref="searchInput"
        v-model="search"
        type="search"
        autocomplete="off"
        placeholder="Search title, description, customer"
        aria-keyshortcuts="/"
        class="form-control pr-9 pl-9"
        @keydown.esc.prevent="onSearchEscape"
      />
      <kbd v-if="!search" class="kbd absolute top-1/2 right-2.5 -translate-y-1/2" aria-hidden="true">/</kbd>
    </div>

    <div class="grid grid-cols-2 gap-2 sm:flex sm:flex-wrap sm:items-center">
      <MultiSelect v-model="status" label="Status" :options="statusOptions" />
      <MultiSelect v-model="priority" label="Priority" :options="priorityOptions" />
      <MultiSelect v-model="category" label="Category" :options="categoryOptions" />
      <MultiSelect v-model="sla" label="SLA" :options="slaOptions" />

      <label class="col-span-2 sm:col-span-1">
        <span class="sr-only">Assignee</span>
        <select
          class="form-control sm:w-44"
          :class="query.assignee ? 'border-indigo-300 text-indigo-800' : ''"
          :value="query.assignee ?? ''"
          @change="onAssignee"
        >
          <option value="">Any assignee</option>
          <option :value="UNASSIGNED">Unassigned</option>
          <option v-for="person in team" :key="person" :value="person">{{ person }}</option>
          <option v-if="query.assignee && query.assignee !== UNASSIGNED && !team.includes(query.assignee)" :value="query.assignee">
            {{ query.assignee }}
          </option>
        </select>
      </label>
    </div>

    <ul v-if="dateChips.length" class="flex flex-wrap gap-2">
      <li v-for="chip in dateChips" :key="chip.key">
        <button
          type="button"
          class="inline-flex min-h-11 items-center gap-1.5 rounded-full border border-indigo-300 bg-indigo-50 px-3 text-sm text-indigo-800 hover:bg-indigo-100 sm:min-h-8"
          :aria-label="`Remove filter: ${chip.label}`"
          @click="emit('update', { [chip.key]: null })"
        >
          {{ chip.label }}
          <X class="size-3.5" aria-hidden="true" />
        </button>
      </li>
    </ul>

    <div class="flex items-center gap-2 lg:ml-auto">
      <BaseButton v-if="filtersActive" variant="ghost" size="sm" @click="emit('clear')">
        <FilterX class="size-4" aria-hidden="true" />
        Clear filters
      </BaseButton>
      <label class="ml-auto flex items-center gap-2 text-sm text-slate-600 lg:ml-0">
        Sort by
        <select class="form-control w-32" :value="query.sort" @change="onSort">
          <option v-for="field in SORT_FIELDS" :key="field" :value="field">{{ SORT_LABELS[field] }}</option>
        </select>
      </label>
      <BaseButton
        size="sm"
        class="min-w-11 sm:min-w-9"
        :aria-label="query.dir === 'asc' ? 'Ascending, switch to descending' : 'Descending, switch to ascending'"
        @click="toggleDirection"
      >
        <ArrowUpNarrowWide v-if="query.dir === 'asc'" class="size-4" aria-hidden="true" />
        <ArrowDownWideNarrow v-else class="size-4" aria-hidden="true" />
      </BaseButton>
    </div>
  </div>
</template>
