<script setup lang="ts">
import { CircleAlert, Pencil, RefreshCw, SearchX, Trash2, X } from 'lucide-vue-next'
import { storeToRefs } from 'pinia'
import { computed, nextTick, onBeforeUnmount, ref, useTemplateRef, watch } from 'vue'
import AppDialog from '@/components/ui/AppDialog.vue'
import BaseButton from '@/components/ui/BaseButton.vue'
import ConfirmDialog from '@/components/ui/ConfirmDialog.vue'
import DiscardChangesDialog from '@/components/ui/DiscardChangesDialog.vue'
import SlaBadge from '@/components/ui/SlaBadge.vue'
import StateMessage from '@/components/ui/StateMessage.vue'
import { useDiscardGuard } from '@/composables/useDiscardGuard'
import { useNow } from '@/composables/useNow'
import { useRefreshHold } from '@/composables/useRefreshHold'
import { loadFailureHint } from '@/api/http'
import { useTicketRouting } from '@/composables/useTicketRouting'
import { formatDateTime } from '@/lib/format'
import { ticketNumber } from '@/lib/ticketMeta'
import { useSessionStore } from '@/stores/session'
import { useTicketDetailStore } from '@/stores/ticketDetail'
import type { TicketChanges } from '@/types/ticket'
import ActivityTimeline from './ActivityTimeline.vue'
import AssistPanel from './AssistPanel.vue'
import CommentComposer from './CommentComposer.vue'
import TicketEditForm from './TicketEditForm.vue'
import TicketProperties from './TicketProperties.vue'

const props = defineProps<{ id: number }>()

const detail = useTicketDetailStore()
const session = useSessionStore()
const { ticket, status, error, conflict, saving, locked, commentDraft, commentSaving } = storeToRefs(detail)
const { closeTicket } = useTicketRouting()
const now = useNow()

const editing = ref(false)
const confirmingDelete = ref(false)
const deleting = ref(false)
const composer = useTemplateRef<InstanceType<typeof CommentComposer>>('composer')
const editForm = useTemplateRef<InstanceType<typeof TicketEditForm>>('editForm')
const guard = useDiscardGuard(() => editing.value && (editForm.value?.isDirty() ?? false))
useRefreshHold(() => confirmingDelete.value || guard.confirming.value || commentDraft.value.trim() !== '')

watch(
  () => props.id,
  (id) => {
    editing.value = false
    confirmingDelete.value = false
    void detail.open(id)
  },
  { immediate: true },
)
onBeforeUnmount(() => detail.close())

const notFound = computed(() => error.value?.code === 'TICKET_NOT_FOUND')

/** Esc and the backdrop close the edit form before the drawer; a changed draft is confirmed first. */
function requestClose(): void {
  if (editing.value) guard.request(() => (editing.value = false))
  else void closeTicket()
}

function requestCloseDrawer(): void {
  guard.request(() => void closeTicket())
}

function onChange(changes: TicketChanges): void {
  void detail.save(changes, { optimistic: true })
}

async function onInsertDraft(draft: string): Promise<void> {
  commentDraft.value = commentDraft.value.trim() ? `${commentDraft.value.trimEnd()}\n\n${draft}` : draft
  await nextTick()
  composer.value?.focus()
}

async function confirmDelete(): Promise<void> {
  deleting.value = true
  const deleted = await detail.remove()
  deleting.value = false
  confirmingDelete.value = false
  if (deleted) void closeTicket()
}
</script>

<template>
  <AppDialog open variant="drawer" labelledby="ticket-drawer-title" :restore-focus="false" @close="requestClose">
    <header class="flex items-start gap-3 border-b border-slate-200 px-5 py-4">
      <div class="min-w-0 flex-1">
        <p class="flex items-center gap-2 text-xs text-slate-600">
          <span class="font-mono tabular-nums">{{ ticketNumber(id) }}</span>
          <span v-if="saving" aria-live="polite">Saving…</span>
        </p>
        <h2 id="ticket-drawer-title" class="mt-0.5 text-lg leading-snug font-semibold text-slate-900">
          {{ ticket?.title ?? (status === 'error' ? 'Ticket unavailable' : 'Loading ticket…') }}
        </h2>
      </div>
      <div class="flex shrink-0 items-center gap-1">
        <template v-if="ticket">
          <BaseButton size="sm" variant="ghost" aria-label="Edit ticket" :disabled="editing" @click="editing = true">
            <Pencil class="size-4" aria-hidden="true" />
          </BaseButton>
          <BaseButton size="sm" variant="ghost" aria-label="Delete ticket" :disabled="locked" @click="confirmingDelete = true">
            <Trash2 class="size-4" aria-hidden="true" />
          </BaseButton>
        </template>
        <BaseButton size="sm" variant="ghost" aria-label="Close" @click="requestCloseDrawer">
          <X class="size-4" aria-hidden="true" />
        </BaseButton>
      </div>
    </header>

    <div class="flex-1 overflow-y-auto">
      <div v-if="status === 'loading'" role="status" class="space-y-4 p-5 motion-safe:animate-pulse">
        <span class="sr-only">Loading ticket</span>
        <div class="grid grid-cols-2 gap-3" aria-hidden="true">
          <span v-for="n in 4" :key="n" class="h-14 rounded bg-slate-100" />
        </div>
        <span class="block h-24 rounded bg-slate-100" aria-hidden="true" />
        <span class="block h-40 rounded bg-slate-100" aria-hidden="true" />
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

      <div v-else-if="ticket" class="space-y-6 p-5">
        <div
          v-if="conflict"
          role="alert"
          class="flex flex-wrap items-center gap-3 rounded-md border border-amber-300 bg-amber-50 px-3 py-2.5 text-sm text-amber-900"
        >
          <p class="flex-1">
            This ticket changed since you opened it. Your last change was not saved.
            <template v-if="editing">What you typed in the form is kept.</template>
          </p>
          <BaseButton size="sm" @click="detail.reload()">
            <RefreshCw class="size-4" aria-hidden="true" />
            Reload
          </BaseButton>
        </div>

        <TicketProperties :ticket="ticket" :team="session.team" :disabled="locked" @change="onChange" />

        <dl class="grid grid-cols-[auto_1fr] gap-x-6 gap-y-2 text-sm">
          <dt class="text-slate-600">Customer</dt>
          <dd class="min-w-0 text-slate-900">
            {{ ticket.customerName }}
            <a
              v-if="ticket.customerEmail"
              :href="`mailto:${ticket.customerEmail}`"
              class="break-all text-indigo-700 hover:underline"
              :class="{ 'ml-1': ticket.customerName }"
            >
              {{ ticket.customerEmail }}
            </a>
          </dd>
          <dt class="text-slate-600">SLA</dt>
          <dd>
            <SlaBadge
              :created-at="ticket.createdAt"
              :due-at="ticket.dueAt"
              :resolved-at="ticket.resolvedAt"
              :now="now"
              verbose
            />
            <span class="ml-2 text-slate-600">due {{ formatDateTime(ticket.dueAt) }}</span>
          </dd>
          <dt class="text-slate-600">Created</dt>
          <dd class="text-slate-900">{{ formatDateTime(ticket.createdAt) }}</dd>
          <dt class="text-slate-600">Updated</dt>
          <dd class="text-slate-900">{{ formatDateTime(ticket.updatedAt) }}</dd>
          <template v-if="ticket.resolvedAt">
            <dt class="text-slate-600">Resolved</dt>
            <dd class="text-slate-900">{{ formatDateTime(ticket.resolvedAt) }}</dd>
          </template>
        </dl>

        <section aria-labelledby="description-heading">
          <h3 id="description-heading" class="mb-2 text-sm font-semibold text-slate-900">
            {{ editing ? 'Edit ticket' : 'Description' }}
          </h3>
          <TicketEditForm
            v-if="editing"
            ref="editForm"
            :ticket="ticket"
            @saved="editing = false"
            @cancel="guard.request(() => (editing = false))"
          />
          <p v-else class="text-sm leading-6 whitespace-pre-wrap text-slate-800">{{ ticket.description }}</p>
        </section>

        <AssistPanel :key="ticket.id" :ticket-id="ticket.id" @insert="onInsertDraft" />

        <section aria-labelledby="activity-heading" class="space-y-4">
          <h3 id="activity-heading" class="text-sm font-semibold text-slate-900">Activity</h3>
          <ActivityTimeline :comments="ticket.comments" :history="ticket.history" :now="now" />
          <CommentComposer
            ref="composer"
            v-model="commentDraft"
            :author="session.currentUser"
            :sending="commentSaving"
            :disabled="locked"
            @submit="detail.addComment(commentDraft)"
          />
        </section>
      </div>
    </div>

    <DiscardChangesDialog :open="guard.confirming.value" @discard="guard.discard" @keep-editing="guard.keepEditing" />
    <ConfirmDialog
      :open="confirmingDelete"
      :title="ticket ? `Delete ${ticketNumber(id)} “${ticket.title}”?` : `Delete ${ticketNumber(id)}?`"
      message="The ticket, its comments and its history will be removed. This cannot be undone."
      confirm-label="Delete ticket"
      :busy="deleting"
      @confirm="confirmDelete"
      @cancel="confirmingDelete = false"
    />
  </AppDialog>
</template>
