<script setup lang="ts">
import { LoaderCircle, Sparkles, X } from 'lucide-vue-next'
import { computed, reactive, ref, useTemplateRef, watch } from 'vue'
import { assistApi } from '@/api/assist'
import AppDialog from '@/components/ui/AppDialog.vue'
import BaseButton from '@/components/ui/BaseButton.vue'
import BaseSelect from '@/components/ui/BaseSelect.vue'
import DiscardChangesDialog from '@/components/ui/DiscardChangesDialog.vue'
import FormField from '@/components/ui/FormField.vue'
import SourcePill from '@/components/ui/SourcePill.vue'
import { useAsyncTask } from '@/composables/useAsyncTask'
import { useDiscardGuard } from '@/composables/useDiscardGuard'
import { useRefreshHold } from '@/composables/useRefreshHold'
import { focusFirstInvalid } from '@/lib/focus'
import {
  fieldErrorsFromServer,
  TICKET_LIMITS,
  trimValues,
  validateTicketForm,
  type FieldErrors,
  type TicketFormValues,
} from '@/lib/ticketForm'
import { CATEGORY_LABELS, PRIORITY_META } from '@/lib/ticketMeta'
import { TICKET_CATEGORIES, TICKET_PRIORITIES } from '@/lib/ticketQuery'
import { useTicketsStore } from '@/stores/tickets'
import type { TicketCategory, TicketPriority } from '@/types/ticket'

const props = defineProps<{ open: boolean; team: string[] }>()
const emit = defineEmits<{ close: []; created: [id: number] }>()

const tickets = useTicketsStore()
const triage = useAsyncTask(assistApi.triage)

const values = reactive<TicketFormValues>({ title: '', description: '', customerName: '', customerEmail: '' })
const priority = ref<TicketPriority>('Medium')
const category = ref<TicketCategory>('General')
const assignee = ref('')
const errors = ref<FieldErrors>({})
const formError = ref<string | null>(null)
const submitted = ref(false)
const saving = ref(false)
const form = useTemplateRef<HTMLFormElement>('form')

const isDirty = () =>
  Object.values(values).some((value) => value.trim() !== '') ||
  priority.value !== 'Medium' ||
  category.value !== 'General' ||
  assignee.value !== ''
const guard = useDiscardGuard(isDirty)
useRefreshHold(() => props.open)

function requestClose(): void {
  guard.request(() => emit('close'))
}

watch(
  () => props.open,
  (open) => {
    if (!open) return
    Object.assign(values, { title: '', description: '', customerName: '', customerEmail: '' })
    priority.value = 'Medium'
    category.value = 'General'
    assignee.value = ''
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

const canSuggest = computed(
  () => values.title.trim().length >= TICKET_LIMITS.titleMin && values.description.trim().length > 0,
)

function suggest(): void {
  void triage.run({ title: values.title.trim(), description: values.description.trim() })
}

function applySuggestion(): void {
  const suggestion = triage.data.value
  if (!suggestion) return
  priority.value = suggestion.priority
  category.value = suggestion.category
}

const suggestionApplied = computed(
  () => triage.data.value?.priority === priority.value && triage.data.value?.category === category.value,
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
    priority: priority.value,
    category: category.value,
    assignee: assignee.value || undefined,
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
    <form ref="form" novalidate @submit.prevent="submit">
      <header class="flex items-center justify-between border-b border-slate-200 px-5 py-4">
        <h2 id="new-ticket-title" class="text-base font-semibold text-slate-900">New ticket</h2>
        <BaseButton size="sm" variant="ghost" aria-label="Close" @click="requestClose">
          <X class="size-4" aria-hidden="true" />
        </BaseButton>
      </header>

      <div class="space-y-4 px-5 py-4">
        <p v-if="formError" role="alert" class="rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-800">
          {{ formError }}
        </p>
        <FormField v-slot="{ control }" label="Title" :error="errors.title">
          <input
            v-bind="control"
            v-model="values.title"
            class="form-control"
            :maxlength="TICKET_LIMITS.titleMax"
            autocomplete="off"
            autofocus
          />
        </FormField>
        <FormField v-slot="{ control }" label="Description" :error="errors.description">
          <textarea
            v-bind="control"
            v-model="values.description"
            rows="4"
            class="form-control"
            :maxlength="TICKET_LIMITS.descriptionMax"
          />
        </FormField>
        <div class="grid gap-4 sm:grid-cols-2">
          <FormField v-slot="{ control }" label="Customer name" :error="errors.customerName" optional>
            <input v-bind="control" v-model="values.customerName" class="form-control" autocomplete="off" />
          </FormField>
          <FormField
            v-slot="{ control }"
            label="Customer email"
            :error="errors.customerEmail"
            hint="A name or an email is required."
            optional
          >
            <input v-bind="control" v-model="values.customerEmail" type="email" class="form-control" autocomplete="off" />
          </FormField>
        </div>

        <div class="rounded-lg border border-slate-200 p-3">
          <div class="flex flex-wrap items-center justify-between gap-2">
            <p class="text-sm text-slate-700">Not sure how to classify it?</p>
            <BaseButton size="sm" :disabled="!canSuggest" :loading="triage.running.value" @click="suggest">
              <LoaderCircle v-if="triage.running.value" class="size-4 motion-safe:animate-spin" aria-hidden="true" />
              <Sparkles v-else class="size-4" aria-hidden="true" />
              Suggest priority &amp; category
            </BaseButton>
          </div>
          <div aria-live="polite">
            <p v-if="triage.error.value" role="alert" class="mt-2 text-sm text-red-700">{{ triage.error.value }}</p>
            <div v-else-if="triage.data.value" class="mt-3 space-y-2 border-t border-slate-200 pt-3 text-sm">
              <div class="flex flex-wrap items-center gap-2">
                <span class="font-medium text-slate-900">
                  Suggested: {{ PRIORITY_META[triage.data.value.priority].label }} priority,
                  {{ CATEGORY_LABELS[triage.data.value.category] }}
                </span>
                <span class="text-slate-600">· customer seems {{ triage.data.value.sentiment }}</span>
                <SourcePill :source="triage.data.value.source" />
              </div>
              <p class="text-slate-700">{{ triage.data.value.rationale }}</p>
              <BaseButton size="sm" variant="secondary" :disabled="suggestionApplied" @click="applySuggestion">
                {{ suggestionApplied ? 'Applied' : 'Apply suggestion' }}
              </BaseButton>
            </div>
          </div>
        </div>

        <div class="grid gap-4 sm:grid-cols-3">
          <FormField v-slot="{ control }" label="Priority">
            <BaseSelect v-bind="control" v-model="priority">
              <option v-for="option in TICKET_PRIORITIES" :key="option" :value="option">
                {{ PRIORITY_META[option].label }}
              </option>
            </BaseSelect>
          </FormField>
          <FormField v-slot="{ control }" label="Category">
            <BaseSelect v-bind="control" v-model="category">
              <option v-for="option in TICKET_CATEGORIES" :key="option" :value="option">
                {{ CATEGORY_LABELS[option] }}
              </option>
            </BaseSelect>
          </FormField>
          <FormField v-slot="{ control }" label="Assignee" optional>
            <BaseSelect v-bind="control" v-model="assignee">
              <option value="">Unassigned</option>
              <option v-for="person in team" :key="person" :value="person">{{ person }}</option>
            </BaseSelect>
          </FormField>
        </div>
      </div>

      <footer class="flex flex-col-reverse gap-2 border-t border-slate-200 px-5 py-4 sm:flex-row sm:justify-end">
        <BaseButton :disabled="saving" @click="requestClose">Cancel</BaseButton>
        <BaseButton type="submit" variant="primary" :loading="saving">Create ticket</BaseButton>
      </footer>
    </form>
    <DiscardChangesDialog :open="guard.confirming.value" @discard="guard.discard" @keep-editing="guard.keepEditing" />
  </AppDialog>
</template>
