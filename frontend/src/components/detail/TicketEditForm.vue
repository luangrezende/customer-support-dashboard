<script setup lang="ts">
import { onMounted, reactive, ref, useTemplateRef } from 'vue'
import BaseButton from '@/components/ui/BaseButton.vue'
import FormField from '@/components/ui/FormField.vue'
import { focusFirstInvalid } from '@/lib/focus'
import {
  clearedContactErrors,
  fieldErrorsFromServer,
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

const values = reactive<TicketFormValues>({
  title: props.ticket.title,
  description: props.ticket.description,
  customerName: props.ticket.customerName ?? '',
  customerEmail: props.ticket.customerEmail ?? '',
})
const errors = ref<FieldErrors>({})
const formError = ref<string | null>(null)
const saving = ref(false)
const form = useTemplateRef<HTMLFormElement>('form')
const titleInput = useTemplateRef<HTMLInputElement>('titleInput')

onMounted(() => titleInput.value?.focus())

/** PATCH carries only what changed, so a concurrent edit to another field is not overwritten. */
function changedFields(): TicketChanges {
  const next = trimValues(values)
  const changes: TicketChanges = {}
  if (next.title !== props.ticket.title) changes.title = next.title
  if (next.description !== props.ticket.description) changes.description = next.description
  if (next.customerName !== (props.ticket.customerName ?? '')) changes.customerName = next.customerName
  if (next.customerEmail !== (props.ticket.customerEmail ?? '')) changes.customerEmail = next.customerEmail
  return changes
}

defineExpose({ isDirty: () => Object.keys(changedFields()).length > 0 })

async function submit(): Promise<void> {
  formError.value = null
  const changes = changedFields()
  errors.value = { ...validateTicketForm(values), ...clearedContactErrors(changes) }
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
  } else if (result.error.isConflict) {
    formError.value = 'This ticket changed since you opened it. Reload it, then apply your edits again.'
  } else {
    errors.value = fieldErrorsFromServer(result.error.fieldErrors)
    formError.value = Object.keys(errors.value).length ? null : result.error.message
    void focusFirstInvalid(form.value)
  }
}
</script>

<template>
  <form ref="form" class="space-y-4" novalidate @submit.prevent="submit">
    <p v-if="formError" role="alert" class="rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-800">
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
      <BaseButton type="submit" variant="primary" :loading="saving">Save changes</BaseButton>
    </div>
  </form>
</template>
