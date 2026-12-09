<script setup lang="ts">
import { computed, onMounted, reactive, ref, useTemplateRef, watch } from 'vue'
import TicketFormFields from '@/components/tickets/TicketFormFields.vue'
import AlertBox from '@/components/ui/AlertBox.vue'
import BaseButton from '@/components/ui/BaseButton.vue'
import { useRefreshHold } from '@/composables/useRefreshHold'
import { focusFirstInvalid } from '@/lib/focus'
import {
  clearedContactErrors,
  fieldErrorsFromServer,
  formValuesFrom,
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
const fields = useTemplateRef<InstanceType<typeof TicketFormFields>>('fields')

onMounted(() => fields.value?.focusTitle())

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
  <form ref="form" aria-label="Edit ticket details" novalidate @submit.prevent="submit">
    <AlertBox v-if="formError" tone="danger" class="mb-4">{{ formError }}</AlertBox>
    <TicketFormFields
      ref="fields"
      v-model:title="values.title"
      v-model:description="values.description"
      v-model:customer-name="values.customerName"
      v-model:customer-email="values.customerEmail"
      :errors="errors"
      :description-rows="6"
    />
    <div class="mt-4 flex flex-col-reverse gap-2 border-t border-line pt-4 sm:flex-row sm:justify-end">
      <BaseButton :disabled="saving" @click="emit('cancel')">Cancel</BaseButton>
      <BaseButton type="submit" variant="primary" :loading="saving" :disabled="detail.locked">Save changes</BaseButton>
    </div>
  </form>
</template>
