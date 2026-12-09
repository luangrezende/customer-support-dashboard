<script setup lang="ts">
import { CircleAlert, CircleCheck, Inbox, SearchX } from 'lucide-vue-next'
import { storeToRefs } from 'pinia'
import { computed, defineAsyncComponent, nextTick, onBeforeUnmount, onMounted, ref, useTemplateRef, watch } from 'vue'
import { RouterView, useRoute, useRouter } from 'vue-router'
import AppHeader from '@/components/app/AppHeader.vue'
import BulkBar from '@/components/tickets/BulkBar.vue'
import FiltersBar from '@/components/tickets/FiltersBar.vue'
import OverviewStrip from '@/components/tickets/OverviewStrip.vue'
import PaginationBar from '@/components/tickets/PaginationBar.vue'
import QueueViews from '@/components/tickets/QueueViews.vue'
import TicketListSkeleton from '@/components/tickets/TicketListSkeleton.vue'
import TicketCardList from '@/components/tickets/TicketCardList.vue'
import type { RowAction } from '@/components/tickets/TicketRowMenu.vue'
import TicketTable from '@/components/tickets/TicketTable.vue'
import TrendChart from '@/components/tickets/TrendChart.vue'
import WorkloadPanel from '@/components/tickets/WorkloadPanel.vue'
import BaseButton from '@/components/ui/BaseButton.vue'
import ConfirmDialog from '@/components/ui/ConfirmDialog.vue'
import StateMessage from '@/components/ui/StateMessage.vue'
import { useKeyboardShortcuts } from '@/composables/useKeyboardShortcuts'
import { BREAKPOINT_LG, BREAKPOINT_SM, useMediaQuery } from '@/composables/useMediaQuery'
import { useRefreshHold } from '@/composables/useRefreshHold'
import { useAutoRefresh } from '@/composables/useAutoRefresh'
import { useNow } from '@/composables/useNow'
import { useTicketRouting } from '@/composables/useTicketRouting'
import { formatRelativeTime } from '@/lib/format'
import { ticketNumber } from '@/lib/ticketMeta'
import { canonicalTicketQuery, nextSort } from '@/lib/ticketQuery'
import { loadFailureHint } from '@/api/http'
import { usePreferencesStore } from '@/stores/preferences'
import { useSessionStore } from '@/stores/session'
import { useTicketsStore } from '@/stores/tickets'
import type { SortField } from '@/types/query'
import type { TicketSummary } from '@/types/ticket'

const tickets = useTicketsStore()
const session = useSessionStore()
const preferences = usePreferencesStore()
const {
  items,
  total,
  status,
  error,
  selectedIds,
  selectedCount,
  bulkSaving,
  overview,
  overviewStatus,
  refreshedAt,
  pageCount,
} = storeToRefs(tickets)
const { query, openTicketId, filtersActive, updateQuery, clearFilters, openTicket } = useTicketRouting()
const now = useNow()
const wide = useMediaQuery(BREAKPOINT_LG)
const smUp = useMediaQuery(BREAKPOINT_SM)

// On phones Team & trend folds away above the queue; the choice survives a reload.
const TEAM_OPEN_KEY = 'supportdesk.teamTrendOpen'
const teamOpen = ref(readTeamOpen())

function readTeamOpen(): boolean {
  try {
    return localStorage.getItem(TEAM_OPEN_KEY) === 'true'
  } catch {
    return false
  }
}

function onTeamToggle(event: Event): void {
  if (smUp.value || !(event.target instanceof HTMLDetailsElement)) return
  teamOpen.value = event.target.open
  try {
    localStorage.setItem(TEAM_OPEN_KEY, String(teamOpen.value))
  } catch {
    // Storage blocked: the panel just starts closed next time.
  }
}

// Loaded the first time it is needed: most visits never create a ticket.
const NewTicketDialog = defineAsyncComponent(() => import('@/components/tickets/NewTicketDialog.vue'))
const newTicketOpen = ref(false)
const newTicketRequested = ref(false)
watch(newTicketOpen, (open) => open && (newTicketRequested.value = true))
useAutoRefresh()
const updatedText = computed(() =>
  refreshedAt.value === null ? null : `Updated ${formatRelativeTime(new Date(refreshedAt.value).toISOString(), now.value)}`,
)
const filtersBar = useTemplateRef<InstanceType<typeof FiltersBar>>('filtersBar')

// Route → store → fetch: the URL is the only writer of the list query.
watch(query, (next) => void tickets.setQuery(next), { immediate: true })

// A hand-edited or stale link keeps showing what the list actually uses, not the values it ignored.
const route = useRoute()
const router = useRouter()
watch(
  () => route.query,
  (raw) => {
    const canonical = canonicalTicketQuery(raw)
    if (canonical) void router.replace({ query: canonical })
  },
  { immediate: true },
)

/*
 * Screen readers hear what a filter, search, sort or page change produced. The text only changes
 * when a load for a new query settles, so a background refresh with the same result stays silent.
 */
const resultsText = ref('')
let announceNext = false
watch(query, () => (announceNext = true))
watch([status, total, pageCount], async ([current]) => {
  if (current !== 'ready') return
  const count = total.value === 0 ? 'No tickets match' : `${total.value} ${total.value === 1 ? 'ticket' : 'tickets'}`
  const text = pageCount.value > 1 && total.value > 0 ? `${count}, page ${query.value.page} of ${pageCount.value}` : count
  const repeat = announceNext && text === resultsText.value
  announceNext = false
  if (repeat) {
    // Same words for a new query: clearing first makes the region count as changed.
    resultsText.value = ''
    await nextTick()
  }
  resultsText.value = text
})

const selectionText = computed(() =>
  selectedCount.value === 0 ? '' : `${selectedCount.value} ${selectedCount.value === 1 ? 'ticket' : 'tickets'} selected`,
)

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

const pendingDelete = ref<TicketSummary | null>(null)
const deleting = ref(false)
useRefreshHold(() => pendingDelete.value !== null)

const deleteMessage = computed(() => {
  const ticket = pendingDelete.value
  if (!ticket) return ''
  const comments = ticket.commentCount
  const extra = comments === 0 ? '' : ` and its ${comments} ${comments === 1 ? 'comment' : 'comments'}`
  return `“${ticket.title}”${extra} will be removed. This can't be undone.`
})

function onRowAction(ticket: TicketSummary, action: RowAction): void {
  if (action === 'open') void openTicket(ticket.id)
  else if (action === 'edit') void openTicket(ticket.id, { edit: true })
  else pendingDelete.value = ticket
}

async function confirmDelete(): Promise<void> {
  const ticket = pendingDelete.value
  if (!ticket || deleting.value) return
  const index = items.value.findIndex((row) => row.id === ticket.id)
  deleting.value = true
  const removed = await tickets.remove(ticket)
  deleting.value = false
  pendingDelete.value = null
  if (!removed) return
  // The menu that opened the dialog went with its row, so focus moves to the row that took its place.
  await nextTick()
  const neighbour = items.value[Math.min(index, items.value.length - 1)]
  const target = (neighbour ? titleButton(neighbour.id) : null) ?? document.getElementById('ticket-queue')
  target?.focus()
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
}, { enabled: () => preferences.shortcutsEnabled })
</script>

<template>
  <div class="min-h-dvh">
    <a
      href="#ticket-queue"
      class="sr-only z-50 rounded-control bg-surface px-3 py-2 text-body font-medium text-accent focus:not-sr-only focus:fixed focus:top-3 focus:left-3 focus:ring-2 focus:ring-accent"
    >
      Skip to tickets
    </a>
    <AppHeader v-model:current-user="currentUser" :people="session.people" @new-ticket="newTicketOpen = true">
      <template #status>
        <p
          v-if="updatedText"
          class="mr-2 hidden items-center gap-1.5 text-label text-ink-subtle sm:flex"
          :title="overviewStatus === 'error' ? 'The last refresh failed; these numbers may be out of date.' : undefined"
        >
          <span
            class="size-1.5 rounded-full"
            :class="overviewStatus === 'error' ? 'bg-risk-fill' : 'bg-ok'"
            aria-hidden="true"
          />
          {{ updatedText }}<template v-if="preferences.autoRefreshPaused"> · auto-refresh paused</template>
          <span v-if="overviewStatus === 'error'" class="sr-only">, the last refresh failed</span>
        </p>
      </template>
    </AppHeader>

    <!-- On a phone the bulk bar is two rows tall; the extra room keeps the last rows and paging above it. -->
    <main class="mx-auto max-w-[1440px] space-y-3 px-4 pt-4 pb-24 sm:px-6" :class="{ 'max-sm:pb-40': selectedCount > 0 }">
      <h1 class="sr-only">Tickets</h1>
      <!-- Live regions are mounted from the start; one mounted together with its text is not announced. -->
      <p class="sr-only" role="status" data-testid="results-status">{{ resultsText }}</p>
      <p class="sr-only" role="status" data-testid="selection-status">{{ selectionText }}</p>

      <OverviewStrip
        :overview="overview"
        :status="overviewStatus"
        :query="query"
        :now="now"
        @retry="tickets.loadOverview()"
      />

      <details
        v-if="overview || overviewStatus !== 'error'"
        class="group max-sm:rounded-panel max-sm:border max-sm:border-line max-sm:bg-surface"
        :open="smUp || teamOpen"
        @toggle="onTeamToggle"
      >
        <summary
          class="flex min-h-11 cursor-pointer list-none items-center justify-between px-4 text-body font-semibold text-ink sm:hidden [&::-webkit-details-marker]:hidden"
        >
          Team &amp; trend
          <span class="text-label font-normal text-ink-subtle group-open:hidden">Show</span>
          <span class="hidden text-label font-normal text-ink-subtle group-open:inline">Hide</span>
        </summary>
        <div v-if="overview" class="grid items-stretch gap-3 max-sm:border-t max-sm:border-line max-sm:p-2 lg:grid-cols-12">
          <WorkloadPanel class="lg:col-span-7" :rows="overview.workload" :query="query" />
          <TrendChart class="lg:col-span-5" :points="overview.trend" />
        </div>
        <div v-else role="status" class="grid gap-3 max-sm:p-2 lg:grid-cols-12">
          <span class="sr-only">Loading team and trend</span>
          <div class="panel h-64 p-4 motion-safe:animate-pulse lg:col-span-7" aria-hidden="true">
            <span class="block h-3 w-28 rounded bg-sunken" />
          </div>
          <div class="panel h-64 p-4 motion-safe:animate-pulse lg:col-span-5" aria-hidden="true">
            <span class="block h-3 w-40 rounded bg-sunken" />
          </div>
        </div>
      </details>

      <section
        id="ticket-queue"
        tabindex="-1"
        aria-labelledby="queue-heading"
        class="scroll-mt-16 rounded-panel border border-line bg-surface"
      >
        <h2 id="queue-heading" class="sr-only">Ticket queue</h2>
        <QueueViews :query="query" :attention-count="overview?.needsAttention ?? null" />
        <FiltersBar
          ref="filtersBar"
          :query="query"
          :team="session.team"
          :filters-active="filtersActive"
          @update="updateQuery"
          @clear="clearFilters"
        />

        <TicketListSkeleton v-if="showSkeleton" />

        <StateMessage
          v-else-if="status === 'error'"
          :icon="CircleAlert"
          tone="error"
          title="Couldn't load tickets"
          :description="loadFailureHint(error)"
        >
          <BaseButton @click="tickets.refresh()">Retry</BaseButton>
        </StateMessage>

        <StateMessage
          v-else-if="items.length === 0 && query.attention && !filtersActive"
          :icon="CircleCheck"
          tone="ok"
          title="All clear"
          description="Nothing is breached, at risk or high priority without an owner."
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
          <BaseButton variant="primary" @click="newTicketOpen = true">New ticket</BaseButton>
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
            :attention="query.attention"
            @open="openTicket"
            @toggle="tickets.toggleSelected"
            @toggle-all="tickets.setPageSelected"
            @sort="onSort"
            @action="onRowAction"
          />
          <TicketCardList
            v-else
            :tickets="items"
            :selected-ids="selectedIds"
            :open-id="openTicketId"
            :now="now"
            :busy="busy"
            :attention="query.attention"
            @open="openTicket"
            @toggle="tickets.toggleSelected"
            @action="onRowAction"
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

    <BulkBar
      v-if="selectedCount > 0"
      :count="selectedCount"
      :team="session.team"
      :saving="bulkSaving"
      @apply="tickets.bulkUpdate"
      @clear="tickets.clearSelection"
    />

    <RouterView />
    <NewTicketDialog
      v-if="newTicketRequested"
      :open="newTicketOpen"
      :team="session.team"
      @close="newTicketOpen = false"
      @created="onCreated"
    />
    <ConfirmDialog
      :open="pendingDelete !== null"
      :title="pendingDelete ? `Delete ticket ${ticketNumber(pendingDelete.id)}?` : ''"
      :message="deleteMessage"
      confirm-label="Delete ticket"
      :busy="deleting"
      @confirm="confirmDelete"
      @cancel="pendingDelete = null"
    />
  </div>
</template>
