<script setup lang="ts">
import { Check, CircleAlert, Clock, Pencil, RefreshCw, SearchX, Sparkles, Trash2, X } from 'lucide-vue-next'
import { storeToRefs } from 'pinia'
import { computed, defineAsyncComponent, nextTick, onBeforeUnmount, ref, useTemplateRef, watch } from 'vue'
import { onBeforeRouteLeave, onBeforeRouteUpdate, useRoute, useRouter } from 'vue-router'
import { assistApi } from '@/api/assist'
import { loadFailureHint } from '@/api/http'
import AlertBox from '@/components/ui/AlertBox.vue'
import AppDialog from '@/components/ui/AppDialog.vue'
import BaseButton from '@/components/ui/BaseButton.vue'
import ConfirmDialog from '@/components/ui/ConfirmDialog.vue'
import IconButton from '@/components/ui/IconButton.vue'
import SlaBadge from '@/components/ui/SlaBadge.vue'
import StateMessage from '@/components/ui/StateMessage.vue'
import { useAsyncTask } from '@/composables/useAsyncTask'
import { useNow } from '@/composables/useNow'
import { useRefreshHold } from '@/composables/useRefreshHold'
import { useTicketRouting } from '@/composables/useTicketRouting'
import { describeChange } from '@/lib/conflict'
import { formatDateTime, formatRelativeTime, slaStateAt } from '@/lib/format'
import { CATEGORY_LABELS, ticketNumber } from '@/lib/ticketMeta'
import { useSessionStore } from '@/stores/session'
import { useTicketDetailStore } from '@/stores/ticketDetail'
import type { SlaState, TicketChanges } from '@/types/ticket'
import ActivityTimeline from './ActivityTimeline.vue'
import CommentComposer from './CommentComposer.vue'
import TicketFacts from './TicketFacts.vue'

// The form is only needed once someone edits, so it stays out of the first load.
type EditFormModule = typeof import('./TicketEditForm.vue')
const TicketEditForm = defineAsyncComponent<EditFormModule['default']>(() => import('./TicketEditForm.vue'))

const props = defineProps<{ id: number }>()

const detail = useTicketDetailStore()
const session = useSessionStore()
const { ticket, status, error, conflict, locked, commentDraft, commentSaving } = storeToRefs(detail)
const { closeTicket } = useTicketRouting()
const route = useRoute()
const router = useRouter()
const now = useNow()

const editing = ref(false)
const confirmingDelete = ref(false)
const deleting = ref(false)
const editForm = useTemplateRef<InstanceType<typeof TicketEditForm>>('editForm')
const editButton = useTemplateRef<InstanceType<typeof IconButton>>('editButton')
const summary = useAsyncTask(() => assistApi.summarize(props.id))

watch(
  () => props.id,
  (id) => {
    editing.value = false
    confirmingDelete.value = false
    summary.reset()
    void detail.open(id)
  },
  { immediate: true },
)
onBeforeUnmount(() => detail.close())

/* The list's "Edit" action links here with ?edit=1: open the form once the ticket is in, and drop the flag. */
const editRequested = ref(false)
watch(
  () => route.query.edit,
  (flag) => {
    if (flag === undefined) return
    if (flag === '1') editRequested.value = true
    const { edit: _edit, ...query } = route.query
    void router.replace({ query })
  },
  { immediate: true },
)
watch(
  [editRequested, status],
  () => {
    if (!editRequested.value || status.value === 'loading' || status.value === 'idle') return
    editRequested.value = false
    if (ticket.value && !locked.value) editing.value = true
  },
  { immediate: true },
)

const notFound = computed(() => error.value?.code === 'TICKET_NOT_FOUND')

// --- Unsaved work: the edit form and the comment draft are both confirmed before they are thrown away.

type DiscardReason = 'edit' | 'comment' | 'both'
const discardPrompt = ref<{ reason: DiscardReason; resolve: (discard: boolean) => void } | null>(null)
/** Set once the ticket is gone, so leaving never asks about a draft that can no longer be posted. */
let leaving = false

const editDirty = () => editing.value && (editForm.value?.isDirty() ?? false)
const commentDirty = () => commentDraft.value.trim() !== ''

function unsaved(): DiscardReason | null {
  const edit = editDirty()
  const comment = commentDirty()
  return edit && comment ? 'both' : edit ? 'edit' : comment ? 'comment' : null
}

function confirmDiscard(reason: DiscardReason): Promise<boolean> {
  discardPrompt.value?.resolve(false)
  return new Promise((resolve) => (discardPrompt.value = { reason, resolve }))
}

function settleDiscard(discard: boolean): void {
  const prompt = discardPrompt.value
  discardPrompt.value = null
  prompt?.resolve(discard)
}

const DISCARD_COPY: Record<DiscardReason, { title: string; message: string; confirm: string; cancel: string }> = {
  edit: {
    title: 'Discard changes?',
    message: "Your edits haven't been saved and will be lost.",
    confirm: 'Discard changes',
    cancel: 'Keep editing',
  },
  comment: {
    title: 'Discard your comment?',
    message: "The comment you started hasn't been posted and will be lost.",
    confirm: 'Discard comment',
    cancel: 'Keep writing',
  },
  both: {
    title: 'Discard your changes?',
    message: "Your ticket edits and the comment you started haven't been saved and will be lost.",
    confirm: 'Discard changes',
    cancel: 'Keep editing',
  },
}
const discardCopy = computed(() => DISCARD_COPY[discardPrompt.value?.reason ?? 'edit'])

// Every way out of the drawer is a navigation (Close, Esc, backdrop, another ticket, Back), so one guard covers them.
async function guardLeave(): Promise<boolean> {
  if (leaving) return true
  const reason = unsaved()
  return reason ? confirmDiscard(reason) : true
}
onBeforeRouteLeave(guardLeave)
onBeforeRouteUpdate((to, from) => (to.params.id === from.params.id ? true : guardLeave()))

useRefreshHold(() => confirmingDelete.value || discardPrompt.value !== null || commentDirty())

async function closeEditForm(): Promise<void> {
  if (editDirty() && !(await confirmDiscard('edit'))) return
  editing.value = false
  await nextTick()
  ;(editButton.value?.$el as HTMLElement | undefined)?.focus()
}

/** Esc and the backdrop close the edit form before the drawer. */
function requestClose(): void {
  if (editing.value) void closeEditForm()
  else void closeTicket()
}

async function onEditSaved(): Promise<void> {
  editing.value = false
  await nextTick()
  ;(editButton.value?.$el as HTMLElement | undefined)?.focus()
}

// --- Inline property saves report "Saving…" then "Saved" in an always-present live region.

const saveNotice = ref<'idle' | 'saving' | 'saved'>('idle')
let noticeTimer: ReturnType<typeof setTimeout> | undefined
let unmounted = false

async function onChange(changes: TicketChanges): Promise<void> {
  clearTimeout(noticeTimer)
  saveNotice.value = 'saving'
  const result = await detail.save(changes, { optimistic: true })
  // The save can settle after the drawer closed; a timer started now would outlive it.
  if (unmounted) return
  saveNotice.value = result.ok ? 'saved' : 'idle'
  if (result.ok) noticeTimer = setTimeout(() => (saveNotice.value = 'idle'), 2000)
}
onBeforeUnmount(() => {
  unmounted = true
  clearTimeout(noticeTimer)
})

// --- A conflict is announced where the user is looking: scrolled into view, with focus on Reload.

const conflictAlert = useTemplateRef<InstanceType<typeof AlertBox>>('conflictAlert')
const reloadButton = useTemplateRef<InstanceType<typeof BaseButton>>('reloadButton')
const changesAlert = useTemplateRef<InstanceType<typeof AlertBox>>('changesAlert')

watch(conflict, async (conflicted) => {
  if (!conflicted) return
  await nextTick()
  // The alert sits at the top of the scroller, which may be scrolled far below it.
  ;(conflictAlert.value?.$el as HTMLElement | undefined)?.scrollIntoView({ block: 'nearest' })
  ;(reloadButton.value?.$el as HTMLElement | undefined)?.focus({ preventScroll: true })
})

// After Reload the Reload button is gone, so focus moves to what replaced it.
watch(
  () => detail.notice,
  async (notice) => {
    if (!notice) return
    await nextTick()
    ;(changesAlert.value?.$el as HTMLElement | undefined)?.focus()
  },
)

async function settleNotice(retry: TicketChanges | null): Promise<void> {
  detail.dismissNotice()
  await nextTick()
  ;(editButton.value?.$el as HTMLElement | undefined)?.focus()
  if (retry) void onChange(retry)
}

async function confirmDelete(): Promise<void> {
  deleting.value = true
  const deleted = await detail.remove()
  deleting.value = false
  confirmingDelete.value = false
  if (deleted) {
    leaving = true
    void closeTicket()
  }
}

const deleteMessage = computed(() => {
  if (!ticket.value) return "The ticket will be removed. This can't be undone."
  const count = ticket.value.comments.length
  const comments = count === 0 ? '' : ` and its ${count} comment${count === 1 ? '' : 's'}`
  return `“${ticket.value.title}”${comments} will be removed. This can't be undone.`
})

const SLA_SURFACE: Record<SlaState, { box: string; icon: string }> = {
  breached: { box: 'bg-breach-soft', icon: 'text-breach' },
  atRisk: { box: 'bg-risk-soft', icon: 'text-risk' },
  onTrack: { box: 'bg-sunken', icon: 'text-ink-faint' },
  met: { box: 'bg-sunken', icon: 'text-ok' },
}
const slaSurface = computed(() => (ticket.value ? SLA_SURFACE[slaStateAt(ticket.value, now.value)] : SLA_SURFACE.onTrack))

const commentCount = computed(() => ticket.value?.comments.length ?? 0)
</script>

<template>
  <AppDialog open variant="drawer" labelledby="ticket-drawer-title" :restore-focus="false" @close="requestClose">
    <header class="shrink-0 border-b border-line px-5 pt-3 pb-4">
      <div class="flex items-start gap-3">
        <div class="min-w-0 flex-1 pt-1">
          <p class="flex min-h-5 flex-wrap items-center gap-x-1.5 text-label text-ink-subtle">
            <span class="font-medium text-ink-muted tabular-nums">{{ ticketNumber(id) }}</span>
            <template v-if="ticket">
              <span aria-hidden="true">·</span>
              <span>{{ CATEGORY_LABELS[ticket.category] }}</span>
              <span aria-hidden="true">·</span>
              <time :datetime="ticket.createdAt" :title="formatDateTime(ticket.createdAt)">
                opened {{ formatRelativeTime(ticket.createdAt, now) }}
              </time>
            </template>
            <span role="status" class="ml-auto inline-flex items-center gap-1 pl-2 text-ink-subtle">
              <template v-if="saveNotice === 'saving'">Saving…</template>
              <template v-else-if="saveNotice === 'saved'">
                <Check class="size-3.5 text-ok" aria-hidden="true" />
                Saved
              </template>
            </span>
          </p>
          <h2 id="ticket-drawer-title" class="mt-1 text-heading font-semibold text-ink [overflow-wrap:anywhere]">
            {{ ticket?.title ?? (status === 'error' ? 'Ticket unavailable' : 'Loading ticket…') }}
          </h2>
        </div>
        <div class="-mr-2 flex shrink-0 items-center">
          <template v-if="ticket">
            <IconButton ref="editButton" label="Edit ticket" :disabled="editing || locked" @click="editing = true">
              <Pencil class="size-4" aria-hidden="true" />
            </IconButton>
            <IconButton label="Delete ticket" :disabled="locked" @click="confirmingDelete = true">
              <Trash2 class="size-4" aria-hidden="true" />
            </IconButton>
          </template>
          <IconButton label="Close" tooltip="Close (Esc)" @click="closeTicket">
            <X class="size-4" aria-hidden="true" />
          </IconButton>
        </div>
      </div>
      <div v-if="ticket" class="mt-3 flex items-center gap-3 rounded-control px-3 py-2.5" :class="slaSurface.box">
        <Clock class="size-4 shrink-0" :class="slaSurface.icon" aria-hidden="true" />
        <span class="sr-only">SLA:</span>
        <SlaBadge
          class="flex-1"
          :created-at="ticket.createdAt"
          :due-at="ticket.dueAt"
          :resolved-at="ticket.resolvedAt"
          :now="now"
          verbose
        />
      </div>
      <!-- Holds the SLA band's place while loading, so the list below does not move when it appears. -->
      <div
        v-else-if="status === 'loading' || status === 'idle'"
        class="mt-3 h-[3.25rem] rounded-control bg-sunken motion-safe:animate-pulse"
        aria-hidden="true"
      />
    </header>

    <div class="min-h-0 flex-1 overflow-y-auto overscroll-contain">
      <!-- The blocks take the heights of the loaded sections (fact rows, description, activity), so the content does not jump on arrival. -->
      <div v-if="status === 'loading' || status === 'idle'" role="status" class="space-y-6 px-5 pt-4 pb-6 motion-safe:animate-pulse">
        <span class="sr-only">Loading ticket</span>
        <div class="grid gap-x-8 gap-y-0.5 sm:grid-cols-2" aria-hidden="true">
          <div v-for="column in 2" :key="column">
            <span v-for="row in 4" :key="row" class="flex min-h-control-sm items-center">
              <span class="h-4 w-full rounded bg-sunken" />
            </span>
          </div>
        </div>
        <div class="border-t border-line pt-5" aria-hidden="true">
          <span class="-mt-1.5 mb-2 block h-8 w-28 rounded-control bg-sunken" />
          <span v-for="line in 3" :key="line" class="flex h-6 items-center">
            <span class="h-4 rounded bg-sunken" :class="line === 3 ? 'w-2/3' : 'w-full'" />
          </span>
        </div>
        <div class="border-t border-line pt-5" aria-hidden="true">
          <span class="mb-3 flex h-5 items-center"><span class="h-4 w-32 rounded bg-sunken" /></span>
          <span class="block h-16 rounded-control bg-sunken" />
        </div>
      </div>

      <StateMessage
        v-else-if="status === 'error' && notFound"
        :icon="SearchX"
        title="This ticket does not exist"
        description="It may have been deleted. Check the number or go back to the list."
      >
        <BaseButton @click="closeTicket">Back to tickets</BaseButton>
      </StateMessage>

      <StateMessage
        v-else-if="status === 'error'"
        :icon="CircleAlert"
        tone="error"
        title="Couldn't load this ticket"
        :description="loadFailureHint(error)"
      >
        <BaseButton @click="detail.open(id)">Retry</BaseButton>
      </StateMessage>

      <div v-else-if="ticket" class="space-y-6 px-5 pt-4 pb-6">
        <AlertBox v-if="conflict" ref="conflictAlert" tone="warning">
          This ticket changed since you opened it. Your last change was not saved.
          <template v-if="editing">What you typed in the form is kept.</template>
          <template #action>
            <BaseButton ref="reloadButton" size="sm" @click="detail.reload()">
              <RefreshCw class="size-4" aria-hidden="true" />
              Reload
            </BaseButton>
          </template>
        </AlertBox>
        <AlertBox v-else-if="detail.notice" ref="changesAlert" tone="info" role="status" tabindex="-1" class="focus-visible:outline-offset-0">
          {{ detail.notice.text }}
          <template #action>
            <BaseButton v-if="detail.notice.retry" size="sm" @click="settleNotice(detail.notice.retry)">
              {{ describeChange(detail.notice.retry) }} again
            </BaseButton>
            <BaseButton size="sm" variant="ghost" @click="settleNotice(null)">Dismiss</BaseButton>
          </template>
        </AlertBox>

        <section aria-label="Ticket details">
          <TicketFacts :ticket="ticket" :team="session.team" :disabled="locked" :now="now" @change="onChange" />
        </section>

        <section
          class="border-t border-line pt-5"
          :aria-labelledby="editing ? undefined : 'description-heading'"
          :aria-label="editing ? 'Edit ticket details' : undefined"
        >
          <TicketEditForm v-if="editing" ref="editForm" :ticket="ticket" @saved="onEditSaved" @cancel="closeEditForm" />
          <template v-else>
            <div class="-mt-1.5 mb-2 flex items-center justify-between gap-3">
              <h3 id="description-heading" class="text-body font-semibold text-ink">Description</h3>
              <BaseButton size="sm" variant="ghost" class="-mr-2.5" :loading="summary.running.value" @click="summary.run()">
                <Sparkles v-if="!summary.running.value" class="size-4" aria-hidden="true" />
                {{ summary.data.value ? 'Summarize again' : 'Summarize' }}
              </BaseButton>
            </div>
            <div aria-live="polite">
              <p v-if="summary.error.value" role="alert" class="mb-3 text-body text-breach">{{ summary.error.value }}</p>
              <div v-else-if="summary.data.value" class="mb-4 border-l-2 border-accent pl-3 text-body">
                <h4 class="sr-only">Summary</h4>
                <p class="text-ink">{{ summary.data.value.summary }}</p>
                <p class="mt-1.5 text-ink"><span class="font-medium">Next step:</span> {{ summary.data.value.nextStep }}</p>
                <p class="mt-1 text-label text-ink-subtle">
                  Summarized by {{ summary.data.value.source === 'model' ? 'the language model' : 'built-in rules' }}.
                </p>
              </div>
            </div>
            <p class="text-body leading-6 whitespace-pre-wrap text-ink [overflow-wrap:anywhere]">{{ ticket.description }}</p>
          </template>
        </section>

        <section aria-labelledby="activity-heading" class="border-t border-line pt-5">
          <h3 id="activity-heading" class="mb-3 text-body font-semibold text-ink">
            Activity
            <span class="font-normal text-ink-subtle">· {{ commentCount }} {{ commentCount === 1 ? 'comment' : 'comments' }}</span>
          </h3>
          <ActivityTimeline :comments="ticket.comments" :history="ticket.history" :customer="ticket" :now="now" />
          <p v-if="commentCount === 0" class="mt-4 text-label text-ink-subtle">
            No comments yet. Comments you add below are recorded on this ticket.
          </p>
        </section>
      </div>
    </div>

    <CommentComposer
      v-if="ticket"
      :key="ticket.id"
      v-model="commentDraft"
      class="shrink-0"
      :class="editing && 'max-sm:hidden'"
      :ticket-id="ticket.id"
      :author="session.currentUser"
      :sending="commentSaving"
      :disabled="locked"
      @submit="detail.addComment(commentDraft)"
    />

    <ConfirmDialog
      :open="discardPrompt !== null"
      :title="discardCopy.title"
      :message="discardCopy.message"
      :confirm-label="discardCopy.confirm"
      :cancel-label="discardCopy.cancel"
      @confirm="settleDiscard(true)"
      @cancel="settleDiscard(false)"
    />
    <ConfirmDialog
      :open="confirmingDelete"
      :title="`Delete ticket ${ticketNumber(id)}?`"
      :message="deleteMessage"
      confirm-label="Delete ticket"
      :busy="deleting"
      @confirm="confirmDelete"
      @cancel="confirmingDelete = false"
    />
  </AppDialog>
</template>
