<script setup lang="ts">
import { ArrowDownWideNarrow, ArrowUpNarrowWide, Search } from 'lucide-vue-next'
import { computed, ref, useTemplateRef, watch } from 'vue'
import BaseButton from '@/components/ui/BaseButton.vue'
import Chip from '@/components/ui/Chip.vue'
import IconButton from '@/components/ui/IconButton.vue'
import MultiSelect from '@/components/ui/MultiSelect.vue'
import SelectMenu from '@/components/ui/SelectMenu.vue'
import { useDebouncedRef } from '@/composables/useDebouncedRef'
import type { FilterPatch } from '@/composables/useTicketRouting'
import { formatDay } from '@/lib/format'
import { usePreferencesStore } from '@/stores/preferences'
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

const preferences = usePreferencesStore()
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

const assigneeOptions = computed(() => {
  const current = props.query.assignee
  const people = current && current !== UNASSIGNED && !props.team.includes(current) ? [...props.team, current] : props.team
  return [
    { value: '', label: 'Any assignee' },
    { value: UNASSIGNED, label: 'Unassigned' },
    ...people.map((name) => ({ value: name, label: name })),
  ]
})

const assignee = computed({
  get: () => props.query.assignee ?? '',
  set: (value: string) => emit('update', { assignee: value || null }),
})

const sortOptions = SORT_FIELDS.map((value) => ({ value, label: SORT_LABELS[value] }))
const sort = computed({
  get: () => props.query.sort,
  set: (value: SortField) => emit('update', { sort: value }),
})

function toggleDirection(): void {
  emit('update', { dir: props.query.dir === 'asc' ? 'desc' : 'asc' })
}

/** Esc clears the text; with nothing to clear it leaves focus where it is rather than dropping it to the page. */
function onSearchEscape(): void {
  if (search.value) search.value = ''
}

defineExpose({
  focusSearch: () => {
    searchInput.value?.focus()
    searchInput.value?.select()
  },
})
</script>

<template>
  <div class="flex flex-col gap-2 border-b border-line p-3 lg:flex-row lg:flex-wrap lg:items-center" role="search">
    <div class="relative lg:w-60 xl:w-96">
      <label for="ticket-search" class="sr-only">Search tickets</label>
      <Search class="pointer-events-none absolute top-1/2 left-2.5 size-4 -translate-y-1/2 text-ink-faint" aria-hidden="true" />
      <input
        id="ticket-search"
        ref="searchInput"
        v-model="search"
        type="search"
        autocomplete="off"
        placeholder="Search title, description, customer or email"
        :aria-keyshortcuts="preferences.shortcutsEnabled ? '/' : undefined"
        class="form-control pr-8 pl-8"
        @keydown.esc.prevent="onSearchEscape"
      />
      <kbd v-if="!search && preferences.shortcutsEnabled" class="kbd absolute top-1/2 right-2.5 -translate-y-1/2 pointer-coarse:hidden" aria-hidden="true">/</kbd>
    </div>

    <div class="flex flex-wrap items-center gap-2">
      <MultiSelect v-model="status" label="Status" :options="statusOptions" />
      <MultiSelect v-model="priority" label="Priority" :options="priorityOptions" />
      <MultiSelect v-model="category" label="Category" :options="categoryOptions" />
      <MultiSelect v-model="sla" label="SLA" :options="slaOptions" />
      <SelectMenu
        v-model="assignee"
        label="Assignee"
        filter
        :options="assigneeOptions"
        :active="query.assignee !== null"
      />
    </div>

    <ul v-if="dateChips.length" class="flex flex-wrap gap-2" aria-label="Date filters">
      <li v-for="chip in dateChips" :key="chip.key">
        <Chip tone="accent" removable :remove-label="`Remove filter: ${chip.label}`" @remove="emit('update', { [chip.key]: null })">
          {{ chip.label }}
        </Chip>
      </li>
    </ul>

    <BaseButton v-if="filtersActive" variant="ghost" size="sm" class="self-start lg:self-auto" @click="emit('clear')">
      Clear filters
    </BaseButton>

    <div class="flex items-center gap-1.5 lg:ml-auto">
      <span class="text-label text-ink-subtle" aria-hidden="true">Sort by</span>
      <SelectMenu v-model="sort" label="Sort by" :options="sortOptions" align="end" />
      <IconButton
        variant="secondary"
        :label="query.dir === 'asc' ? 'Ascending, switch to descending' : 'Descending, switch to ascending'"
        @click="toggleDirection"
      >
        <ArrowUpNarrowWide v-if="query.dir === 'asc'" class="size-4" aria-hidden="true" />
        <ArrowDownWideNarrow v-else class="size-4" aria-hidden="true" />
      </IconButton>
    </div>
  </div>
</template>
