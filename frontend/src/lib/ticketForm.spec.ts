import { describe, expect, it } from 'vitest'
import { clearedContactErrors, fieldErrorsFromServer, formValuesFrom, validateTicketForm } from './ticketForm'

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

  it('can leave the name-or-email rule to the caller', () => {
    expect(validateTicketForm({ ...valid, customerName: '' }, { requireContact: false })).toEqual({})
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

describe('formValuesFrom', () => {
  it('turns a missing name or email into an empty field', () => {
    const ticket = { title: 'A title', description: 'Body', customerName: null, customerEmail: 'a@b.co' }

    expect(formValuesFrom(ticket)).toEqual({ title: 'A title', description: 'Body', customerName: '', customerEmail: 'a@b.co' })
  })
})

describe('clearedContactErrors', () => {
  it('allows clearing one field while the other stays', () => {
    expect(clearedContactErrors({ customerName: null }, { customerName: '', customerEmail: 'a@b.co' })).toEqual({})
    expect(clearedContactErrors({ customerEmail: null }, { customerName: 'Ana', customerEmail: '' })).toEqual({})
  })

  it('rejects clearing the last way to reach the customer', () => {
    expect(clearedContactErrors({ customerName: null }, { customerName: '', customerEmail: '' })).toEqual({
      customerEmail: 'Keep a customer name or an email.',
    })
    expect(clearedContactErrors({ customerName: null, customerEmail: null }, { customerName: ' ', customerEmail: '' }))
      .toHaveProperty('customerEmail', 'Keep a customer name or an email.')
  })

  it('does not block an edit that clears nothing', () => {
    expect(clearedContactErrors({ customerName: 'Ana' }, { customerName: 'Ana', customerEmail: '' })).toEqual({})
    expect(clearedContactErrors({}, { customerName: '', customerEmail: '' })).toEqual({})
  })
})
