import { describe, expect, it } from 'vitest'
import {
  blankForm,
  clearedContactErrors,
  fieldErrorsFromServer,
  formValuesFrom,
  isBlankForm,
  lengthNotice,
  validateTicketForm,
} from './ticketForm'

describe('lengthNotice', () => {
  it('stays quiet while the value is far from the limit', () => {
    expect(lengthNotice('x'.repeat(50), 120)).toBeNull()
  })

  it('counts down close to the limit', () => {
    expect(lengthNotice('x'.repeat(110), 120)).toEqual({ text: '10 characters left', over: false })
    expect(lengthNotice('x'.repeat(119), 120)).toEqual({ text: '1 character left', over: false })
  })

  it('says how far past the limit a pasted value is instead of cutting it', () => {
    expect(lengthNotice('x'.repeat(170), 120)).toEqual({ text: '50 characters over the limit', over: true })
  })

  it('measures the trimmed value, like validation', () => {
    expect(lengthNotice(`  ${'x'.repeat(120)}  `, 120)).toEqual({ text: '0 characters left', over: false })
  })
})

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
    expect(validateTicketForm({ ...valid, customerName: ' ' })).toEqual({ customer: 'Add a customer name or email.' })
  })

  it('can leave the name-or-email rule to the caller', () => {
    expect(validateTicketForm({ ...valid, customerName: '' }, { requireContact: false })).toEqual({})
  })

  it.each([
    'a@b.com?subject=x',
    'a b@example.com',
    'Ana <a@example.com>',
    'a@b.c',
    'a@-.com',
    'a@example-.com',
    'a@example.com/x',
    `${'a'.repeat(250)}@b.com`,
  ])('rejects %s as an email', (customerEmail) => {
    expect(validateTicketForm({ ...valid, customerEmail }).customerEmail).toBe('Enter a valid email address.')
  })

  it.each(["o'brien+tag@mail.example.co.uk", 'ana_souza@example.com'])('accepts %s as an email', (customerEmail) => {
    expect(validateTicketForm({ ...valid, customerEmail }).customerEmail).toBeUndefined()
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
      customer: 'Keep a customer name or an email.',
    })
    expect(clearedContactErrors({ customerName: null, customerEmail: null }, { customerName: ' ', customerEmail: '' }))
      .toHaveProperty('customer', 'Keep a customer name or an email.')
  })

  it('does not block an edit that clears nothing', () => {
    expect(clearedContactErrors({ customerName: 'Ana' }, { customerName: 'Ana', customerEmail: '' })).toEqual({})
    expect(clearedContactErrors({}, { customerName: '', customerEmail: '' })).toEqual({})
  })
})

describe('blankForm', () => {
  it('starts every new ticket from the same defaults and spots any change', () => {
    const form = blankForm()

    expect(form).toMatchObject({ title: '', priority: 'Medium', category: 'General', assignee: '' })
    expect(isBlankForm(form)).toBe(true)
    expect(isBlankForm({ ...form, title: '  ' })).toBe(true)
    expect(isBlankForm({ ...form, priority: 'High' })).toBe(false)
    expect(blankForm()).not.toBe(form)
  })
})
