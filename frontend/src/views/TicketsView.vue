<script setup lang="ts">
import { CircleAlert, CircleCheck, Inbox, Plus, SearchX } from 'lucide-vue-next'
import { storeToRefs } from 'pinia'
import { computed, nextTick, onBeforeUnmount, onMounted, ref, useTemplateRef, watch } from 'vue'
import { RouterView } from 'vue-router'
import AppHeader from '@/components/app/AppHeader.vue'
import BulkBar from '@/components/tickets/BulkBar.vue'
import FiltersBar from '@/components/tickets/FiltersBar.vue'
import NewTicketDialog from '@/components/tickets/NewTicketDialog.vue'
import OverviewStrip from '@/components/tickets/OverviewStrip.vue'
import PaginationBar from '@/components/tickets/PaginationBar.vue'
import QueueViews from '@/components/tickets/QueueViews.vue'
import TicketListSkeleton from '@/components/tickets/TicketListSkeleton.vue'
import TicketCardList from '@/components/tickets/TicketCardList.vue'
import TicketTable from '@/components/tickets/TicketTable.vue'
import TrendChart from '@/components/tickets/TrendChart.vue'
import WorkloadPanel from '@/components/tickets/WorkloadPanel.vue'
import BaseButton from '@/components/ui/BaseButton.vue'
import StateMessage from '@/components/ui/StateMessage.vue'
import { useKeyboardShortcuts } from '@/composables/useKeyboardShortcuts'
import { useMediaQuery } from '@/composables/useMediaQuery'
import { useAutoRefresh } from '@/composables/useAutoRefresh'
import { useNow } from '@/composables/useNow'
import { useTicketRouting } from '@/composables/useTicketRouting'
import { formatRelativeTime } from '@/lib/format'
import { nextSort } from '@/lib/ticketQuery'
import { loadFailureHint } from '@/api/http'
import { useSessionStore } from '@/stores/session'
import { useTicketsStore } from '@/stores/tickets'
import type { SortField } from '@/types/query'

const tickets = useTicketsStore()
const session = useSessionStore()
const { items, total, status, error, selectedIds, selectedCount, bulkSaving, overview, refreshedAt, pageCount } =
  storeToRefs(tickets)
const { query, openTicketId, filtersActive, updateQuery, clearFilters, openTicket } = useTicketRouting()
const now = useNow()
const wide = useMediaQuery('(min-width: 640px)')

const newTicketOpen = ref(false)
useAutoRefresh()
const updatedText = computed(() =>
  refreshedAt.value === null ? null : `Updated ${formatRelativeTime(new Date(refreshedAt.value).toISOString(), now.value)}`,
)
const filtersBar = useTemplateRef<InstanceType<typeof FiltersBar>>('filtersBar')

// Route → store → fetch: the URL is the only writer of the list query.
watch(query, (next) => void tickets.setQuery(next), { immediate: true })

// A deletion or a bulk change can leave the user past the last page.
watch([status, total, () => items.value.length], () => {
  if (status.value === 'ready' && items.value.length === 0 && query.value.page > pageCount.value) {
    void updateQuery({ page: pageCount.value }, { replace: true })
  }
})

onMounted(() => {
  void tickets.loadOverview()
  void session.loadTeam()
})
onBeforeUnmount(() => tickets.cancelRequests())

const currentUser = computed({
  get: () => session.currentUser,
  set: (name: string) => session.setCurrentUser(name),
})

const showSkeleton = computed(() => status.value === 'loading' && items.value.length === 0)
const busy = computed(() => status.value === 'loading' && items.value.length > 0)

// Where the open ticket sat in the list, so focus can land on its neighbour once it is deleted.
let openIndex = -1
watch([openTicketId, items], ([id]) => {
  if (id !== null) {
    const index = items.value.findIndex((ticket) => ticket.id === id)
    if (index !== -1) openIndex = index
  }
})

watch(
  openTicketId,
  async (id, previous) => {
    if (id !== null || previous == null) return
    await nextTick()
    const fallback = items.value[Math.min(openIndex, items.value.length - 1)]
    const target =
      titleButton(previous) ?? (fallback ? titleButton(fallback.id) : null) ?? document.getElementById('ticket-queue')
    target?.focus()
  },
  { flush: 'post' },
)

function titleButton(id: number): HTMLElement | null {
  return document.querySelector<HTMLElement>(`[data-ticket-title="${id}"]`)
}

function onSort(field: SortField): void {
  void updateQuery(nextSort(query.value, field))
}

function onCreated(id: number): void {
  newTicketOpen.value = false
  void openTicket(id)
}

useKeyboardShortcuts({
  '/': (event) => {
    if (openTicketId.value !== null) return
    event.preventDefault()
    filtersBar.value?.focusSearch()
  },
  n: (event) => {
    event.preventDefault()
    newTicketOpen.value = true
  },
  Escape: () => {
    if (openTicketId.value === null) tickets.clearSelection()
  },
})
</script>

<template>
  <div class="min-h-dvh">
    <a
      href="#ticket-queue"
      class="sr-only z-50 rounded-control bg-surface px-3 py-2 text-body font-medium text-accent focus:not-sr-only focus:fixed focus:top-3 focus:left-3 focus:ring-2 focus:ring-accent"
    >
      Skip to tickets
    </a>
    <AppHeader v-model:current-user="currentUser" :people="session.people" @new-ticket="newTicketOpen = true" />

    <main class="mx-auto max-w-[1440px] space-y-5 px-4 py-6 sm:px-6">
      <div class="flex flex-wrap items-end justify-between gap-2">
        <div>
          <h1 class="text-heading font-semibold tracking-tight text-ink">Tickets</h1>
          <p class="mt-0.5 text-body text-ink-muted">What needs a response, who is on it and what is about to slip.</p>
        </div>
        <p v-if="updatedText" class="text-label text-ink-muted">{{ updatedText }}</p>
      </div>

      <OverviewStrip :overview="overview" :query="query" :now="now" />

      <div v-if="overview" class="grid items-start gap-4 lg:grid-cols-3">
        <WorkloadPanel class="lg:col-span-2" :rows="overview.workload" :query="query" />
        <TrendChart :points="overview.trend" />
      </div>

      <section
        id="ticket-queue"
        tabindex="-1"
        aria-labelledby="queue-heading"
        class="scroll-mt-20 rounded-panel border border-line bg-surface"
      >
        <h2 id="queue-heading" class="sr-only">Ticket queue</h2>
        <QueueViews :query="query" :attention-count="overview?.needsAttention ?? null" />
        <FiltersBar
          ref="filtersBar"
          :query="query"
          :team="session.team"
          :filters-active="filtersActive"
          @update="(patch, options) => updateQuery(patch, options)"
          @clear="clearFilters"
        />

        <BulkBar
          v-if="selectedCount > 0"
          :count="selectedCount"
          :team="session.team"
          :saving="bulkSaving"
          @apply="tickets.bulkUpdate"
          @clear="tickets.clearSelection"
        />

        <TicketListSkeleton v-if="showSkeleton" />

        <StateMessage
          v-else-if="status === 'error'"
          :icon="CircleAlert"
          tone="error"
          title="Couldn't load tickets"
          :description="loadFailureHint(error)"
        >
          <BaseButton @click="tickets.load()">Retry</BaseButton>
        </StateMessage>

        <StateMessage
          v-else-if="items.length === 0 && query.attention && !filtersActive"
          :icon="CircleCheck"
          title="Nothing needs attention"
          description="No breached, at-risk or unassigned high-priority tickets right now."
        />

        <StateMessage
          v-else-if="items.length === 0 && filtersActive"
          :icon="SearchX"
          title="No tickets match these filters"
          description="Try a broader search or remove a filter."
        >
          <BaseButton @click="clearFilters">Clear filters</BaseButton>
        </StateMessage>

        <StateMessage
          v-else-if="items.length === 0 && status === 'ready'"
          :icon="Inbox"
          title="The queue is empty"
          description="New tickets show up here as soon as they are created."
        >
          <BaseButton variant="primary" @click="newTicketOpen = true">
            <Plus class="size-4" aria-hidden="true" />
            New ticket
          </BaseButton>
        </StateMessage>

        <template v-else-if="items.length > 0">
          <TicketTable
            v-if="wide"
            :tickets="items"
            :selected-ids="selectedIds"
            :open-id="openTicketId"
            :sort="query.sort"
            :dir="query.dir"
            :now="now"
            :busy="busy"
            @open="openTicket"
            @toggle="tickets.toggleSelected"
            @toggle-all="tickets.setPageSelected"
            @sort="onSort"
          />
          <TicketCardList
            v-else
            :tickets="items"
            :selected-ids="selectedIds"
            :open-id="openTicketId"
            :now="now"
            :busy="busy"
            @open="openTicket"
            @toggle="tickets.toggleSelected"
          />
          <PaginationBar
            :page="query.page"
            :page-size="query.pageSize"
            :page-count="pageCount"
            :total="total"
            @page="(page) => updateQuery({ page })"
            @page-size="(pageSize) => updateQuery({ pageSize })"
          />
        </template>
      </section>
    </main>

    <RouterView />
    <NewTicketDialog
      :open="newTicketOpen"
      :team="session.team"
      @close="newTicketOpen = false"
      @created="onCreated"
    />
  </div>
</template>
