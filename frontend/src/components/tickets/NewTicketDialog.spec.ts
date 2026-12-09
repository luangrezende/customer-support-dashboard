import { flushPromises, mount } from '@vue/test-utils'
import { createPinia } from 'pinia'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import AppDialog from '@/components/ui/AppDialog.vue'
import { json } from '@/test/fixtures'
import NewTicketDialog from './NewTicketDialog.vue'

const suggestion = {
  priority: 'High',
  category: 'Billing',
  sentiment: 'frustrated',
  rationale: 'Mentions a double charge.',
  source: 'rules',
}

function mountDialog() {
  return mount(NewTicketDialog, { props: { open: true, team: [] }, global: { plugins: [createPinia()] } })
}

async function fill(wrapper: ReturnType<typeof mountDialog>) {
  await wrapper.get('input').setValue('Charged twice')
  await wrapper.get('textarea').setValue('I was billed two times.')
}

describe('NewTicketDialog', () => {
  beforeEach(() => {
    HTMLDialogElement.prototype.showModal = vi.fn()
    HTMLDialogElement.prototype.close = vi.fn()
  })
  afterEach(() => vi.unstubAllGlobals())

  it('ignores every close path while the ticket is being saved', async () => {
    vi.stubGlobal('fetch', vi.fn(() => new Promise<Response>(() => {})))
    const wrapper = mountDialog()
    await fill(wrapper)
    await wrapper.get('input[type="email"]').setValue('a@example.com')
    await wrapper.get('form').trigger('submit')
    await flushPromises()

    wrapper.findComponent(AppDialog).vm.$emit('close')
    await wrapper.get('button[aria-label="Close"]').trigger('click')
    await flushPromises()

    expect(wrapper.emitted('close')).toBeUndefined()
    expect(wrapper.text()).not.toContain('Discard')
  })

  it('clears the triage suggestion when the description changes', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(json(suggestion)))
    const wrapper = mountDialog()
    await fill(wrapper)
    await wrapper.get('button[aria-label="Suggest priority and category"]').trigger('click')
    await flushPromises()
    expect(wrapper.text()).toContain('Suggested: High')

    await wrapper.get('textarea').setValue('I was billed three times.')

    expect(wrapper.text()).not.toContain('Suggested: High')
  })
})
