<script setup lang="ts">
import { computed, onMounted, reactive, ref, useTemplateRef, watch } from 'vue'
import BaseButton from '@/components/ui/BaseButton.vue'
import FormField from '@/components/ui/FormField.vue'
import { useRefreshHold } from '@/composables/useRefreshHold'
import { focusFirstInvalid } from '@/lib/focus'
import {
  clearedContactErrors,
  fieldErrorsFromServer,
  formValuesFrom,
  TICKET_LIMITS,
  trimValues,
  validateTicketForm,
  type FieldErrors,
  type TicketFormValues,
} from '@/lib/ticketForm'
import { useTicketDetailStore } from '@/stores/ticketDetail'
import { useToastStore } from '@/stores/toasts'
import type { TicketChanges, TicketDetail } from '@/types/ticket'

const props = defineProps<{ ticket: TicketDetail }>()
const emit = defineEmits<{ saved: []; cancel: [] }>()

const detail = useTicketDetailStore()
const toasts = useToastStore()

const FIELDS = ['title', 'description', 'customerName', 'customerEmail'] as const

/** What the server had when the form was last aligned with it; edits are measured against this. */
const base = reactive<TicketFormValues>(formValuesFrom(props.ticket))
const values = reactive<TicketFormValues>({ ...base })
const errors = ref<FieldErrors>({})
const formError = ref<string | null>(null)
const saving = ref(false)
const form = useTemplateRef<HTMLFormElement>('form')
const titleInput = useTemplateRef<HTMLInputElement>('titleInput')

onMounted(() => titleInput.value?.focus())

// After a reload the fields the user did not touch follow the server; the ones they edited stay as typed.
watch(
  () => props.ticket,
  (next) => {
    const fresh = formValuesFrom(next)
    for (const field of FIELDS) {
      if (values[field].trim() === base[field]) values[field] = fresh[field]
    }
    Object.assign(base, fresh)
  },
)

/** PATCH carries only what changed, so a concurrent edit to another field is not overwritten. Clearing a contact field sends null. */
function changedFields(): TicketChanges {
  const next = trimValues(values)
  const changes: TicketChanges = {}
  if (next.title !== base.title) changes.title = next.title
  if (next.description !== base.description) changes.description = next.description
  if (next.customerName !== base.customerName) changes.customerName = next.customerName || null
  if (next.customerEmail !== base.customerEmail) changes.customerEmail = next.customerEmail || null
  return changes
}

const dirty = computed(() => Object.keys(changedFields()).length > 0)
useRefreshHold(() => dirty.value)

defineExpose({ isDirty: () => dirty.value })

async function submit(): Promise<void> {
  if (detail.locked) return
  formError.value = null
  const changes = changedFields()
  errors.value = { ...validateTicketForm(values, { requireContact: false }), ...clearedContactErrors(changes, values) }
  if (Object.keys(errors.value).length > 0) {
    void focusFirstInvalid(form.value)
    return
  }

  if (Object.keys(changes).length === 0) {
    emit('saved')
    return
  }

  saving.value = true
  const result = await detail.save(changes, { optimistic: false })
  saving.value = false

  if (result.ok) {
    toasts.success('Ticket updated.')
    emit('saved')
  } else if (!result.error.isConflict) {
    // A conflict is reported once, by the drawer's banner.
    errors.value = fieldErrorsFromServer(result.error.fieldErrors)
    formError.value = Object.keys(errors.value).length ? null : result.error.message
    void focusFirstInvalid(form.value)
  }
}
</script>

<template>
  <form ref="form" class="space-y-4" novalidate @submit.prevent="submit">
    <p v-if="formError" role="alert" class="rounded-control border border-breach/25 bg-breach-soft px-3 py-2 text-body text-breach">
      {{ formError }}
    </p>
    <FormField v-slot="{ control }" label="Title" :error="errors.title">
      <input ref="titleInput" v-bind="control" v-model="values.title" class="form-control" :maxlength="TICKET_LIMITS.titleMax" />
    </FormField>
    <FormField v-slot="{ control }" label="Description" :error="errors.description">
      <textarea
        v-bind="control"
        v-model="values.description"
        rows="6"
        class="form-control"
        :maxlength="TICKET_LIMITS.descriptionMax"
      />
    </FormField>
    <div class="grid gap-4 sm:grid-cols-2">
      <FormField v-slot="{ control }" label="Customer name" :error="errors.customerName" optional>
        <input v-bind="control" v-model="values.customerName" class="form-control" autocomplete="off" />
      </FormField>
      <FormField v-slot="{ control }" label="Customer email" :error="errors.customerEmail" optional>
        <input v-bind="control" v-model="values.customerEmail" type="email" class="form-control" autocomplete="off" />
      </FormField>
    </div>
    <div class="flex justify-end gap-2">
      <BaseButton :disabled="saving" @click="emit('cancel')">Cancel</BaseButton>
      <BaseButton type="submit" variant="primary" :loading="saving" :disabled="detail.locked">Save changes</BaseButton>
    </div>
  </form>
</template>
