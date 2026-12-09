import { mount } from '@vue/test-utils'
import { nextTick } from 'vue'
import { describe, expect, it } from 'vitest'
import MenuButton from '@/components/ui/MenuButton.vue'

describe('MenuButton popover', () => {
  it('moves focus to the first item once it opens', async () => {
    const wrapper = mount(MenuButton, {
      attachTo: document.body,
      props: { label: 'Set status', items: [{ value: 'Open', label: 'Open' }] },
    })

    await wrapper.find('button').trigger('click')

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

    expect(document.activeElement).toBe(trigger.element)
    wrapper.unmount()
  })
})
