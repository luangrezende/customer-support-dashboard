import { flushPromises, mount } from '@vue/test-utils'
import { nextTick } from 'vue'
import { describe, expect, it } from 'vitest'
import MenuButton from '@/components/ui/MenuButton.vue'
import { fitPanel } from './usePopover'

describe('MenuButton popover', () => {
  it('moves focus to the first item once it opens', async () => {
    const wrapper = mount(MenuButton, {
      attachTo: document.body,
      props: { label: 'Set status', items: [{ value: 'Open', label: 'Open' }] },
    })

    await wrapper.find('button').trigger('click')
    await flushPromises()

    expect(document.activeElement?.getAttribute('role')).toBe('menuitem')
    wrapper.unmount()
  })

  it('does not steal focus when it was closed again before the tick finished', async () => {
    const wrapper = mount(MenuButton, {
      attachTo: document.body,
      props: { label: 'Set status', items: [{ value: 'Open', label: 'Open' }] },
    })
    const trigger = wrapper.find('button')
    trigger.element.focus()

    // The open watcher runs on the next flush and then waits one more tick; close in between.
    void trigger.trigger('click')
    await Promise.resolve()
    await trigger.trigger('click')
    await nextTick()
    await flushPromises()

    expect(document.activeElement).toBe(trigger.element)
    wrapper.unmount()
  })
})

describe('fitPanel', () => {
  const phone = { width: 390, height: 844 }
  const trigger = (left: number, top: number, width = 100, height = 36) => ({
    left,
    right: left + width,
    top,
    bottom: top + height,
  })

  it('keeps the preferred spot when the panel fits there', () => {
    const fit = fitPanel(trigger(16, 100), { width: 192, height: 200 }, phone, { placement: 'bottom', align: 'start' })

    expect(fit).toEqual({ placement: 'bottom', align: 'start', shift: 0, maxHeight: null })
  })

  it('opens upwards when there is no room below and more room above', () => {
    const fit = fitPanel(trigger(16, 700), { width: 192, height: 150 }, phone, { placement: 'bottom', align: 'start' })

    expect(fit.placement).toBe('top')
  })

  it('caps the height to the roomier side when the panel fits on neither', () => {
    const fit = fitPanel(trigger(16, 200), { width: 192, height: 500 }, { width: 390, height: 700 }, {
      placement: 'bottom',
      align: 'start',
    })

    expect(fit.placement).toBe('bottom')
    expect(fit.maxHeight).toBe(700 - 8 - 236 - 4)
  })

  it('lines up with the right edge of the trigger when the left edge would spill off screen', () => {
    const fit = fitPanel(trigger(212, 500), { width: 192, height: 200 }, phone, { placement: 'bottom', align: 'start' })

    expect(fit).toMatchObject({ align: 'end', shift: 0 })
  })

  it('nudges a wide panel back on screen when neither edge of a small trigger keeps it inside', () => {
    // The shortcuts button on a phone: 36 px wide near the left, with a 320 px panel aligned to its right edge.
    const fit = fitPanel(trigger(110, 6, 36), { width: 320, height: 330 }, phone, { placement: 'bottom', align: 'end' })

    expect(fit.align).toBe('end')
    expect(146 - 320 + fit.shift).toBe(8)
  })
})
