export interface TicketFormValues {
  title: string
  description: string
  customerName: string
  customerEmail: string
}

export type TicketFormField = keyof TicketFormValues
export type FieldErrors = Partial<Record<TicketFormField, string>>

export const TICKET_LIMITS = {
  titleMin: 3,
  titleMax: 120,
  descriptionMax: 4000,
  customerNameMax: 100,
  customerEmailMax: 254,
} as const

const EMAIL = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

/** Mirrors the API rules so most mistakes are caught before a round trip. */
export function validateTicketForm(values: TicketFormValues): FieldErrors {
  const errors: FieldErrors = {}
  const title = values.title.trim()
  const description = values.description.trim()
  const name = values.customerName.trim()
  const email = values.customerEmail.trim()

  if (!title) errors.title = 'Add a title.'
  else if (title.length < TICKET_LIMITS.titleMin) errors.title = `Use at least ${TICKET_LIMITS.titleMin} characters.`
  else if (title.length > TICKET_LIMITS.titleMax) errors.title = `Keep it within ${TICKET_LIMITS.titleMax} characters.`

  if (!description) errors.description = 'Describe the problem.'
  else if (description.length > TICKET_LIMITS.descriptionMax) {
    errors.description = `Keep it within ${TICKET_LIMITS.descriptionMax} characters.`
  }

  if (name.length > TICKET_LIMITS.customerNameMax) {
    errors.customerName = `Keep it within ${TICKET_LIMITS.customerNameMax} characters.`
  }

  if (email && (!EMAIL.test(email) || email.length > TICKET_LIMITS.customerEmailMax)) {
    errors.customerEmail = 'Enter a valid email address.'
  } else if (!name && !email) {
    errors.customerEmail = 'Add a customer name or email.'
  }

  return errors
}

/**
 * The API rejects a blank customer name or email on update, so an edit may change them but not clear
 * them. Only fields that actually changed are checked: a ticket that never had a name keeps its null.
 */
export function clearedContactErrors(changes: { customerName?: string; customerEmail?: string }): FieldErrors {
  const errors: FieldErrors = {}
  if (changes.customerName === '') errors.customerName = 'A customer name cannot be removed, only changed.'
  if (changes.customerEmail === '') errors.customerEmail = 'A customer email cannot be removed, only changed.'
  return errors
}

export function trimValues(values: TicketFormValues): TicketFormValues {
  return {
    title: values.title.trim(),
    description: values.description.trim(),
    customerName: values.customerName.trim(),
    customerEmail: values.customerEmail.trim(),
  }
}

/** Server keys may arrive PascalCased or as JSON paths; match them to form fields case-insensitively. */
export function fieldErrorsFromServer(serverErrors: Record<string, string[]>): FieldErrors {
  const fields: TicketFormField[] = ['title', 'description', 'customerName', 'customerEmail']
  const errors: FieldErrors = {}
  for (const [key, messages] of Object.entries(serverErrors)) {
    const normalized = key.replace(/^\$\./, '').toLowerCase()
    const field = fields.find((candidate) => candidate.toLowerCase() === normalized)
    if (field && messages[0]) errors[field] = messages[0]
  }
  return errors
}
