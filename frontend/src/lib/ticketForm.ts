import type { TicketCategory, TicketPriority } from '@/types/ticket'

export interface TicketFormValues {
  title: string
  description: string
  customerName: string
  customerEmail: string
}

export type TicketFormField = keyof TicketFormValues
/** `customer` is the name-or-email rule, which belongs to the pair rather than to either field. */
export type FieldErrors = Partial<Record<TicketFormField | 'customer', string>>

export interface NewTicketFormValues extends TicketFormValues {
  priority: TicketPriority
  category: TicketCategory
  /** Empty means unassigned. */
  assignee: string
}

export function blankForm(): NewTicketFormValues {
  return {
    title: '',
    description: '',
    customerName: '',
    customerEmail: '',
    priority: 'Medium',
    category: 'General',
    assignee: '',
  }
}

export function isBlankForm(values: NewTicketFormValues): boolean {
  const blank = blankForm()
  return (Object.keys(blank) as (keyof NewTicketFormValues)[]).every((key) => values[key].trim() === blank[key])
}

export const TICKET_LIMITS = {
  titleMin: 3,
  titleMax: 120,
  descriptionMax: 4000,
  customerNameMax: 100,
  customerEmailMax: 254,
} as const

const COUNTER_SHARE = 0.85

export interface LengthNotice {
  text: string
  over: boolean
}

/**
 * Fields are never cut at the limit (a paste would lose text silently); instead a counter appears
 * once the value is close to it and turns into an "over" note past it. Length is measured the way
 * validation measures it, on the trimmed value.
 */
export function lengthNotice(value: string, max: number): LengthNotice | null {
  const length = value.trim().length
  if (length > max) {
    const excess = length - max
    return { text: `${excess} ${excess === 1 ? 'character' : 'characters'} over the limit`, over: true }
  }
  if (length < max * COUNTER_SHARE) return null
  const left = max - length
  return { text: `${left} ${left === 1 ? 'character' : 'characters'} left`, over: false }
}

// Same rule as the API: a plain address, no query strings or display names.
const EMAIL = /^[A-Za-z0-9._%+'-]+@(?:[A-Za-z0-9](?:[A-Za-z0-9-]*[A-Za-z0-9])?\.)+[A-Za-z]{2,}$/

const CONTACT_REQUIRED = 'Add a customer name or email.'
const CONTACT_KEPT = 'Keep a customer name or an email.'

/**
 * Mirrors the API rules so most mistakes are caught before a round trip. A new ticket needs a
 * customer name or an email; an edit checks that separately, because only clearing one is a problem.
 */
export function validateTicketForm(values: TicketFormValues, { requireContact = true } = {}): FieldErrors {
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
  }
  if (requireContact && !name && !email) errors.customer = CONTACT_REQUIRED

  return errors
}

/** The values an edit form starts from: a missing name or email is an empty field. */
export function formValuesFrom(ticket: {
  title: string
  description: string
  customerName: string | null
  customerEmail: string | null
}): TicketFormValues {
  return {
    title: ticket.title,
    description: ticket.description,
    customerName: ticket.customerName ?? '',
    customerEmail: ticket.customerEmail ?? '',
  }
}

/**
 * The API clears a customer name or email when sent null, as long as the ticket keeps the other.
 * Only an edit that clears a field is checked, so a ticket that never had either is not blocked.
 */
export function clearedContactErrors(
  changes: { customerName?: string | null; customerEmail?: string | null },
  values: Pick<TicketFormValues, 'customerName' | 'customerEmail'>,
): FieldErrors {
  const clearing = changes.customerName === null || changes.customerEmail === null
  if (!clearing || values.customerName.trim() || values.customerEmail.trim()) return {}
  return { customer: CONTACT_KEPT }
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
