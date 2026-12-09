import { flushPromises, mount } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createDefaultQuery } from '@/lib/ticketQuery'
import { json, makeDetail, makeSummary, page, problem, recorded } from '@/test/fixtures'
import { useTicketDetailStore } from '@/stores/ticketDetail'
import { useTicketsStore } from '@/stores/tickets'
import TicketEditForm from './TicketEditForm.vue'

describe('TicketEditForm', () => {
  const fetchMock = vi.fn()

  beforeEach(async () => {
    setActivePinia(createPinia())
    fetchMock.mockReset()
    vi.stubGlobal('fetch', fetchMock)
    fetchMock.mockResolvedValueOnce(json(page([makeSummary()])))
    await useTicketsStore().setQuery(createDefaultQuery())
    fetchMock.mockResolvedValueOnce(json(makeDetail()))
    await useTicketDetailStore().open(1001)
    fetchMock.mockClear()
    vi.useFakeTimers()
  })

  afterEach(() => {
    vi.useRealTimers()
  })

  function mountForm() {
    const detail = useTicketDetailStore()
    const wrapper = mount(TicketEditForm, { props: { ticket: detail.ticket! } })
    return { wrapper, detail }
  }

  const patches = () => fetchMock.mock.calls.map((call) => recorded(call)).filter((call) => call.method === 'PATCH')

  it('sends null when the name is cleared and an email remains', async () => {
    const { wrapper } = mountForm()
    fetchMock.mockResolvedValueOnce(json(makeDetail({ customerName: null, version: 2 })))

    await wrapper.find('fieldset input').setValue('')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(patches().map((call) => call.body)).toEqual([{ version: 1, customerName: null }])
    expect(wrapper.emitted('saved')).toHaveLength(1)
  })

  it('shows an inline error and sends nothing when both name and email are cleared', async () => {
    const { wrapper } = mountForm()
    const [name, email] = wrapper.findAll('fieldset input')

    await name!.setValue('')
    await email!.setValue('')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(wrapper.text()).toContain('Keep a customer name or an email.')
    const groupError = wrapper.find('fieldset p.text-breach').attributes('id')
    expect(name!.attributes('aria-describedby')).toBe(groupError)
    expect(email!.attributes('aria-describedby')).toBe(groupError)
    expect(name!.attributes('aria-invalid')).toBe('true')
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('shows only the drawer banner on a conflict and keeps what was typed through the reload', async () => {
    const { wrapper, detail } = mountForm()
    const description = wrapper.find('textarea')
    const title = wrapper.find('input')
    fetchMock.mockResolvedValueOnce(problem(409, { title: 'Conflict', code: 'TICKET_VERSION_CONFLICT' }))

    await description.setValue('My rewrite')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(detail.conflict).toBe(true)
    expect(wrapper.find('[role="alert"]').exists()).toBe(false)
    expect(wrapper.find('button[type="submit"]').attributes('disabled')).toBeDefined()

    fetchMock.mockResolvedValueOnce(json(makeDetail({ title: 'Renamed elsewhere', version: 5 })))
    await detail.reload()
    await wrapper.setProps({ ticket: detail.ticket! })

    expect((description.element as HTMLTextAreaElement).value).toBe('My rewrite')
    expect((title.element as HTMLInputElement).value).toBe('Renamed elsewhere')

    fetchMock.mockResolvedValueOnce(json(makeDetail({ title: 'Renamed elsewhere', description: 'My rewrite', version: 6 })))
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(patches().at(-1)?.body).toEqual({ version: 5, description: 'My rewrite' })
  })
})
