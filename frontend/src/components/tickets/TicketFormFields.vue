<script setup lang="ts">
import { useId, useTemplateRef } from 'vue'
import FormField from '@/components/ui/FormField.vue'
import { TICKET_LIMITS, type FieldErrors } from '@/lib/ticketForm'

const { errors, descriptionRows = 5, autofocusTitle = false } = defineProps<{
  errors: FieldErrors
  descriptionRows?: number
  /** For a form that opens with its dialog; a form mounted later calls `focusTitle()`. */
  autofocusTitle?: boolean
}>()

const title = defineModel<string>('title', { required: true })
const description = defineModel<string>('description', { required: true })
const customerName = defineModel<string>('customerName', { required: true })
const customerEmail = defineModel<string>('customerEmail', { required: true })

const id = useId()
const nameId = `${id}-name`
const emailId = `${id}-email`
const groupErrorId = `${id}-customer-error`
const titleInput = useTemplateRef<HTMLInputElement>('titleInput')

/** Both inputs carry the group's "name or email" error, so either one announces it. */
function customerControl(field: 'customerName' | 'customerEmail') {
  const ownErrorId = `${field === 'customerName' ? nameId : emailId}-error`
  const describedBy = [errors[field] ? ownErrorId : null, errors.customer ? groupErrorId : null].filter(Boolean).join(' ')
  return {
    id: field === 'customerName' ? nameId : emailId,
    ownErrorId,
    'aria-invalid': errors[field] || errors.customer ? ('true' as const) : undefined,
    'aria-describedby': describedBy || undefined,
  }
}

defineExpose({ focusTitle: () => titleInput.value?.focus() })
</script>

<template>
  <div class="space-y-4">
    <FormField v-slot="{ control }" label="Title" :error="errors.title">
      <input
        ref="titleInput"
        v-bind="control"
        v-model="title"
        class="form-control"
        :maxlength="TICKET_LIMITS.titleMax"
        autocomplete="off"
        :autofocus="autofocusTitle || undefined"
      />
    </FormField>
    <FormField v-slot="{ control }" label="Description" :error="errors.description">
      <textarea
        v-bind="control"
        v-model="description"
        :rows="descriptionRows"
        class="form-control resize-y"
        :maxlength="TICKET_LIMITS.descriptionMax"
      />
    </FormField>

    <fieldset>
      <legend class="mb-1 text-body font-medium text-ink">
        Customer <span class="font-normal text-ink-subtle">(name or email)</span>
      </legend>
      <div class="grid gap-x-3 gap-y-2 sm:grid-cols-2">
        <div v-for="field in ['customerName', 'customerEmail'] as const" :key="field">
          <label :for="customerControl(field).id" class="mb-1 block text-label text-ink-muted">
            <span class="sr-only">Customer </span>{{ field === 'customerName' ? 'Name' : 'Email' }}
          </label>
          <input
            v-if="field === 'customerName'"
            :id="customerControl(field).id"
            v-model="customerName"
            class="form-control"
            autocomplete="off"
            :maxlength="TICKET_LIMITS.customerNameMax"
            :aria-invalid="customerControl(field)['aria-invalid']"
            :aria-describedby="customerControl(field)['aria-describedby']"
          />
          <input
            v-else
            :id="customerControl(field).id"
            v-model="customerEmail"
            type="email"
            class="form-control"
            autocomplete="off"
            :aria-invalid="customerControl(field)['aria-invalid']"
            :aria-describedby="customerControl(field)['aria-describedby']"
          />
          <p v-if="errors[field]" :id="customerControl(field).ownErrorId" class="mt-1 text-label text-breach">
            {{ errors[field] }}
          </p>
        </div>
      </div>
      <p v-if="errors.customer" :id="groupErrorId" class="mt-1 text-label text-breach">{{ errors.customer }}</p>
    </fieldset>
  </div>
</template>
