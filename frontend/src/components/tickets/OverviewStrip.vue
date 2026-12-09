<script setup lang="ts">
import { CircleAlert } from 'lucide-vue-next'
import { computed } from 'vue'
import { RouterLink } from 'vue-router'
import BaseButton from '@/components/ui/BaseButton.vue'
import { ACTIVE_STATUSES, ATTENTION_VIEW, queryKey, resetFilters, ticketsLocation, utcDay } from '@/lib/ticketQuery'
import type { LoadStatus } from '@/stores/tickets'
import type { TicketQuery } from '@/types/query'
import type { TicketOverview } from '@/types/ticket'

const props = defineProps<{
  overview: TicketOverview | null
  status: LoadStatus
  query: TicketQuery
  now: number
}>()

const emit = defineEmits<{ retry: [] }>()

interface Link {
  /** Visible text, also the accessible name. */
  text: string
  hint: string
  filter: Partial<TicketQuery>
  tone?: 'breach' | 'risk'
}

interface Cell {
  label: string
  figure: number
  /** The figure turns red while it is above zero. */
  urgent?: boolean
  main: Omit<Link, 'text'>
  links: Link[]
}

function plural(count: number, one: string, many = `${one}s`): string {
  return count === 1 ? one : many
}

const cells = computed<Cell[]>(() => {
  const o = props.overview
  if (!o) return []
  const today = utcDay(props.now)
  // The API counts a ticket once even when it is late and unowned; breached and at risk never overlap,
  // so what is left is high priority, unassigned and still on track.
  const highUnassigned = Math.max(0, o.needsAttention - o.breached - o.atRisk)
  const attention: Link[] = [
    {
      text: `${o.breached} breached`,
      hint: 'Past the SLA, unresolved',
      filter: { ...ACTIVE_STATUSES, sla: ['breached'] },
      tone: o.breached > 0 ? 'breach' : undefined,
    },
    {
      text: `${o.atRisk} at risk`,
      hint: 'Under 25% of the SLA window left',
      filter: { sla: ['atRisk'] },
      tone: o.atRisk > 0 ? 'risk' : undefined,
    },
  ]
  if (highUnassigned > 0) {
    attention.push({
      text: `${highUnassigned} high unassigned`,
      hint: 'High priority, nobody on it, still within the SLA',
      filter: { ...ACTIVE_STATUSES, priority: ['High'], assignee: 'unassigned', sla: ['onTrack'] },
    })
  }
  return [
    {
      label: 'Needs attention',
      figure: o.needsAttention,
      urgent: true,
      main: { hint: 'Breached, at risk or high priority with nobody on it', filter: { ...ATTENTION_VIEW } },
      links: attention,
    },
    {
      label: 'Unassigned',
      figure: o.unassigned,
      main: { hint: 'Unresolved, nobody on it', filter: { ...ACTIVE_STATUSES, assignee: 'unassigned' } },
      links: [{ text: 'Assign now', hint: 'Unresolved tickets with nobody on them', filter: { ...ACTIVE_STATUSES, assignee: 'unassigned' } }],
    },
    {
      label: 'Open backlog',
      figure: o.open + o.inProgress,
      main: { hint: 'Open and in progress', filter: { ...ACTIVE_STATUSES } },
      links: [
        { text: `${o.open} open`, hint: 'Waiting for a first response', filter: { status: ['Open'] } },
        { text: `${o.inProgress} in progress`, hint: 'Being worked on', filter: { status: ['InProgress'] } },
        { text: `${o.byPriority.high} high`, hint: 'Unresolved, high priority', filter: { ...ACTIVE_STATUSES, priority: ['High'] } },
      ],
    },
    {
      label: 'Resolved today',
      figure: o.resolvedToday,
      main: { hint: 'Resolved since 00:00 UTC', filter: { resolvedFrom: today } },
      links: [
        {
          text: `${o.createdToday} new ${plural(o.createdToday, 'ticket')}`,
          hint: 'Created since 00:00 UTC',
          filter: { createdFrom: today },
        },
      ],
    },
  ]
})

function linkQuery(filter: Partial<TicketQuery>): TicketQuery {
  return { ...resetFilters(props.query), ...filter }
}

const currentKey = computed(() => queryKey({ ...props.query, page: 1 }))

function isActive(filter: Partial<TicketQuery>): boolean {
  return queryKey(linkQuery(filter)) === currentKey.value
}

/** A second click on the active link clears it again. */
function target(filter: Partial<TicketQuery>) {
  return ticketsLocation(isActive(filter) ? resetFilters(props.query) : linkQuery(filter))
}

const TONES = { breach: 'text-breach font-medium', risk: 'text-risk font-medium' } as const
</script>

<template>
  <section aria-label="Summary" class="panel overflow-hidden">
    <div v-if="!overview && status === 'error'" class="flex min-h-26 flex-wrap items-center gap-3 px-4 py-3" role="alert">
      <CircleAlert class="size-5 text-breach" aria-hidden="true" />
      <p class="text-body text-ink">
        <span class="font-medium">Couldn't load the summary.</span>
        <span class="text-ink-muted"> The queue below still works.</span>
      </p>
      <BaseButton size="sm" class="ml-auto" @click="emit('retry')">Retry</BaseButton>
    </div>

    <div v-else-if="!overview" role="status" class="grid grid-cols-2 gap-px bg-line lg:grid-cols-[1.4fr_1fr_1.2fr_1fr]">
      <span class="sr-only">Loading the summary</span>
      <div v-for="cell in 4" :key="cell" class="h-26 bg-surface px-4 py-3" aria-hidden="true">
        <span class="block h-3 w-24 rounded bg-sunken motion-safe:animate-pulse" />
        <span class="mt-2.5 block h-7 w-10 rounded bg-sunken motion-safe:animate-pulse" />
        <span class="mt-2.5 block h-3 w-36 max-w-full rounded bg-sunken motion-safe:animate-pulse" />
      </div>
    </div>

    <nav v-else aria-label="Overview">
      <ul class="grid grid-cols-2 gap-px bg-line lg:grid-cols-[1.4fr_1fr_1.2fr_1fr]">
        <li
          v-for="cell in cells"
          :key="cell.label"
          class="flex min-h-26 min-w-0 flex-col px-4 py-3"
          :class="isActive(cell.main.filter) ? 'bg-accent-soft' : 'bg-surface'"
        >
          <RouterLink
            :to="target(cell.main.filter)"
            :title="cell.main.hint"
            class="group -mx-1 flex flex-col self-start rounded-control px-1"
            :aria-current="isActive(cell.main.filter) ? 'true' : undefined"
          >
            <span
              class="text-label"
              :class="cell.urgent ? 'font-semibold text-ink' : 'font-medium text-ink-muted'"
            >
              {{ cell.label }}
            </span>
            <span
              class="mt-1 text-figure font-semibold tabular-nums group-hover:underline group-hover:decoration-1 group-hover:underline-offset-4"
              :class="cell.urgent && cell.figure > 0 ? 'text-breach' : 'text-ink'"
            >
              {{ cell.figure }}
            </span>
          </RouterLink>
          <!-- Every link carries its own leading dot and the row is shifted left by one dot, so the clip hides
               the dot that starts each wrapped line instead of leaving one dangling at a line end. -->
          <div class="-mx-1 mt-auto -mb-1 overflow-hidden px-1 pt-1 pb-1">
            <p class="-ml-4 flex flex-wrap items-center text-label text-ink-subtle">
              <span v-for="link in cell.links" :key="link.text" class="inline-flex items-center">
                <span class="w-4 text-center text-ink-faint" aria-hidden="true">·</span>
                <RouterLink
                  :to="target(link.filter)"
                  :title="link.hint"
                  class="rounded-[0.25rem] tabular-nums underline-offset-2 hover:underline pointer-coarse:py-1"
                  :class="[
                    link.tone ? TONES[link.tone] : 'text-ink-muted hover:text-ink',
                    isActive(link.filter) && 'font-semibold text-accent underline',
                  ]"
                  :aria-current="isActive(link.filter) ? 'true' : undefined"
                >
                  {{ link.text }}
                </RouterLink>
              </span>
            </p>
          </div>
        </li>
      </ul>
    </nav>
  </section>
</template>
