<script setup lang="ts">
import { Check, Sparkles, X } from 'lucide-vue-next'
import { computed, nextTick, reactive, ref, useId, useTemplateRef, watch } from 'vue'
import { assistApi } from '@/api/assist'
import AlertBox from '@/components/ui/AlertBox.vue'
import AppDialog from '@/components/ui/AppDialog.vue'
import BaseButton from '@/components/ui/BaseButton.vue'
import BaseSelect from '@/components/ui/BaseSelect.vue'
import DiscardChangesDialog from '@/components/ui/DiscardChangesDialog.vue'
import FormField from '@/components/ui/FormField.vue'
import IconButton from '@/components/ui/IconButton.vue'
import { useAsyncTask } from '@/composables/useAsyncTask'
import { useDiscardGuard } from '@/composables/useDiscardGuard'
import { useMediaQuery } from '@/composables/useMediaQuery'
import { useRefreshHold } from '@/composables/useRefreshHold'
import { focusFirstInvalid } from '@/lib/focus'
import {
  blankForm,
  fieldErrorsFromServer,
  isBlankForm,
  TICKET_LIMITS,
  trimValues,
  validateTicketForm,
  type FieldErrors,
} from '@/lib/ticketForm'
import { CATEGORY_LABELS, PRIORITY_META } from '@/lib/ticketMeta'
import { TICKET_CATEGORIES, TICKET_PRIORITIES } from '@/lib/ticketQuery'
import { useTicketsStore } from '@/stores/tickets'
import TicketFormFields from './TicketFormFields.vue'

const props = defineProps<{ open: boolean; team: string[] }>()
const emit = defineEmits<{ close: []; created: [id: number] }>()

const tickets = useTicketsStore()
const triage = useAsyncTask(assistApi.triage)

const values = reactive(blankForm())
const errors = ref<FieldErrors>({})
const formError = ref<string | null>(null)
const submitted = ref(false)
const saving = ref(false)
const form = useTemplateRef<HTMLFormElement>('form')
const suggestionArea = useTemplateRef<HTMLElement>('suggestionArea')
const suggestionId = useId()
// On a touch screen focusing the title would raise the keyboard over half the form before anyone reads it.
const finePointer = useMediaQuery('(pointer: fine)')

const guard = useDiscardGuard(() => !isBlankForm(values))
useRefreshHold(() => props.open)

function requestClose(): void {
  if (saving.value) return
  guard.request(() => emit('close'))
}

watch(
  () => props.open,
  (open) => {
    if (!open) return
    Object.assign(values, blankForm())
    errors.value = {}
    formError.value = null
    submitted.value = false
    triage.reset()
  },
)

// Errors appear after the first submit attempt, then follow the user's typing.
watch(values, () => {
  if (submitted.value) errors.value = validateTicketForm(values)
})

// A suggestion describes the text it was made from; once that changes it no longer applies.
watch([() => values.title, () => values.description], () => triage.reset())

const canSuggest = computed(
  () => values.title.trim().length >= TICKET_LIMITS.titleMin && values.description.trim().length > 0,
)

async function suggest(): Promise<void> {
  await triage.run({ title: values.title.trim(), description: values.description.trim() })
  // On a phone the answer lands below the fold; bring it into view without moving focus.
  await nextTick()
  suggestionArea.value?.scrollIntoView?.({ block: 'nearest' })
}

function applySuggestion(): void {
  const suggestion = triage.data.value
  if (!suggestion) return
  values.priority = suggestion.priority
  values.category = suggestion.category
}

const suggestionApplied = computed(
  () => triage.data.value?.priority === values.priority && triage.data.value?.category === values.category,
)

async function submit(): Promise<void> {
  submitted.value = true
  formError.value = null
  errors.value = validateTicketForm(values)
  if (Object.keys(errors.value).length > 0) {
    void focusFirstInvalid(form.value)
    return
  }

  const fields = trimValues(values)
  saving.value = true
  const result = await tickets.create({
    title: fields.title,
    description: fields.description,
    customerName: fields.customerName || undefined,
    customerEmail: fields.customerEmail || undefined,
    priority: values.priority,
    category: values.category,
    assignee: values.assignee || undefined,
  })
  saving.value = false

  if (result.ok) {
    emit('created', result.ticket.id)
    return
  }
  errors.value = fieldErrorsFromServer(result.error.fieldErrors)
  formError.value = Object.keys(errors.value).length ? null : result.error.message
  void focusFirstInvalid(form.value)
}
</script>

<template>
  <AppDialog :open="open" labelledby="new-ticket-title" wide @close="requestClose">
    <form ref="form" class="flex min-h-0 flex-1 flex-col" novalidate @submit.prevent="submit">
      <header class="flex shrink-0 items-center justify-between gap-3 border-b border-line py-2.5 pr-3 pl-5">
        <h2 id="new-ticket-title" class="text-heading font-semibold text-ink">New ticket</h2>
        <IconButton label="Close" tooltip="Close (Esc)" @click="requestClose">
          <X class="size-4" aria-hidden="true" />
        </IconButton>
      </header>

      <div class="min-h-0 flex-1 space-y-5 overflow-y-auto overscroll-contain px-5 py-4">
        <AlertBox v-if="formError" tone="danger">{{ formError }}</AlertBox>
        <TicketFormFields
          v-model:title="values.title"
          v-model:description="values.description"
          v-model:customer-name="values.customerName"
          v-model:customer-email="values.customerEmail"
          :errors="errors"
          :description-rows="4"
          :autofocus-title="finePointer"
        />

        <div class="border-t border-line pt-4">
          <div class="grid grid-cols-2 items-end gap-3 sm:grid-cols-[1fr_1fr_1.25fr_auto]">
            <FormField v-slot="{ control }" label="Priority">
              <BaseSelect v-bind="control" v-model="values.priority">
                <option v-for="option in TICKET_PRIORITIES" :key="option" :value="option">
                  {{ PRIORITY_META[option].label }}
                </option>
              </BaseSelect>
            </FormField>
            <FormField v-slot="{ control }" label="Category">
              <BaseSelect v-bind="control" v-model="values.category">
                <option v-for="option in TICKET_CATEGORIES" :key="option" :value="option">
                  {{ CATEGORY_LABELS[option] }}
                </option>
              </BaseSelect>
            </FormField>
            <FormField v-slot="{ control }" label="Assignee" class="col-span-2 sm:col-span-1">
              <BaseSelect v-bind="control" v-model="values.assignee">
                <option value="">Unassigned</option>
                <option v-for="person in team" :key="person" :value="person">{{ person }}</option>
              </BaseSelect>
            </FormField>
            <BaseButton
              variant="ghost"
              class="col-span-2 max-sm:justify-self-start sm:col-span-1"
              aria-label="Suggest priority and category"
              :aria-describedby="triage.data.value ? suggestionId : undefined"
              :title="canSuggest ? 'Suggest priority and category from the text' : 'Add a title and a description first'"
              :disabled="!canSuggest"
              :loading="triage.running.value"
              @click="suggest"
            >
              <Sparkles v-if="!triage.running.value" class="size-4" aria-hidden="true" />
              Suggest
            </BaseButton>
          </div>

          <div ref="suggestionArea" aria-live="polite">
            <p v-if="triage.error.value" role="alert" class="mt-3 text-body text-breach">{{ triage.error.value }}</p>
            <div
              v-else-if="triage.data.value"
              :id="suggestionId"
              class="mt-3 flex flex-wrap items-start gap-x-3 gap-y-2 border-l-2 border-accent pl-3"
            >
              <div class="min-w-0 flex-1 basis-64">
                <p class="text-body text-ink">
                  <span class="font-medium">
                    Suggested: {{ PRIORITY_META[triage.data.value.priority].label }} ·
                    {{ CATEGORY_LABELS[triage.data.value.category] }}.
                  </span>
                  Customer sounds {{ triage.data.value.sentiment }}.
                </p>
                <p class="mt-0.5 text-label text-ink-subtle">
                  {{ triage.data.value.rationale }}
                  {{ triage.data.value.source === 'model' ? 'Suggested by the language model.' : 'Suggested by built-in rules.' }}
                </p>
              </div>
              <BaseButton size="sm" variant="secondary" :disabled="suggestionApplied" @click="applySuggestion">
                <Check v-if="suggestionApplied" class="size-4" aria-hidden="true" />
                {{ suggestionApplied ? 'Applied' : 'Apply' }}
              </BaseButton>
            </div>
          </div>
        </div>
      </div>

      <footer class="flex shrink-0 justify-end gap-2 border-t border-line px-5 py-3 max-sm:*:flex-1">
        <BaseButton :disabled="saving" @click="requestClose">Cancel</BaseButton>
        <BaseButton type="submit" variant="primary" :loading="saving">Create ticket</BaseButton>
      </footer>
    </form>
    <DiscardChangesDialog :open="guard.confirming.value" @discard="guard.discard" @keep-editing="guard.keepEditing" />
  </AppDialog>
</template>
