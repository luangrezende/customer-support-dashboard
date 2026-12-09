import { describe, expect, it } from 'vitest'
import { clearedContactErrors, fieldErrorsFromServer, validateTicketForm } from './ticketForm'

const valid = {
  title: 'Invoice shows the wrong VAT',
  description: 'The March invoice charges 23% instead of 21%.',
  customerName: 'Lena Fischer',
  customerEmail: '',
}

describe('validateTicketForm', () => {
  it('accepts a complete ticket with only a customer name', () => {
    expect(validateTicketForm(valid)).toEqual({})
  })

  it('checks title length after trimming', () => {
    expect(validateTicketForm({ ...valid, title: '  ab ' }).title).toBe('Use at least 3 characters.')
    expect(validateTicketForm({ ...valid, title: 'x'.repeat(121) }).title).toBe('Keep it within 120 characters.')
  })

  it('requires a customer name or email', () => {
    expect(validateTicketForm({ ...valid, customerName: ' ' }).customerEmail).toBe('Add a customer name or email.')
  })

  it('rejects a malformed email', () => {
    expect(validateTicketForm({ ...valid, customerEmail: 'lena@' }).customerEmail).toBe('Enter a valid email address.')
  })
})

describe('fieldErrorsFromServer', () => {
  it('maps server keys to form fields regardless of casing', () => {
    expect(fieldErrorsFromServer({ Title: ['Too short.'], '$.customerEmail': ['Invalid.'], Version: ['x'] })).toEqual({
      title: 'Too short.',
      customerEmail: 'Invalid.',
    })
  })
})

describe('clearedContactErrors', () => {
  it('rejects clearing a contact field the update would blank', () => {
    expect(clearedContactErrors({ customerName: '' }).customerName).toMatch(/cannot be removed/)
    expect(clearedContactErrors({ customerEmail: '' }).customerEmail).toMatch(/cannot be removed/)
  })

  it('allows changing a field or leaving it out', () => {
    expect(clearedContactErrors({ customerName: 'Ana' })).toEqual({})
    expect(clearedContactErrors({})).toEqual({})
  })
})
