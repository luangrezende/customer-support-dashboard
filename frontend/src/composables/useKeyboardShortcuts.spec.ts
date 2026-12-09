import { mount } from '@vue/test-utils'
import { defineComponent } from 'vue'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { useKeyboardShortcuts } from './useKeyboardShortcuts'

function mountShortcuts(handler: () => void) {
  return mount(
    defineComponent({
      setup() {
        useKeyboardShortcuts({ n: handler })
        return () => null
      },
    }),
  )
}

function press(init: KeyboardEventInit, target: EventTarget = window): void {
  target.dispatchEvent(new KeyboardEvent('keydown', { bubbles: true, cancelable: true, ...init }))
}

describe('useKeyboardShortcuts', () => {
  afterEach(() => {
    document.body.innerHTML = ''
  })

  it('fires a letter shortcut for lowercase and uppercase (Caps Lock, Shift)', () => {
    const handler = vi.fn()
    const wrapper = mountShortcuts(handler)

    press({ key: 'n' })
    press({ key: 'N' })

    expect(handler).toHaveBeenCalledTimes(2)
    wrapper.unmount()
  })

  it('ignores presses with a modifier', () => {
    const handler = vi.fn()
    const wrapper = mountShortcuts(handler)

    press({ key: 'N', ctrlKey: true })
    press({ key: 'n', metaKey: true })
    press({ key: 'n', altKey: true })

    expect(handler).not.toHaveBeenCalled()
    wrapper.unmount()
  })

  it('ignores single-key shortcuts while they are turned off, but keeps Escape', () => {
    const letter = vi.fn()
    const escape = vi.fn()
    const wrapper = mount(
      defineComponent({
        setup() {
          useKeyboardShortcuts({ n: letter, Escape: escape }, { enabled: () => false })
          return () => null
        },
      }),
    )

    press({ key: 'n' })
    press({ key: 'Escape' })

    expect(letter).not.toHaveBeenCalled()
    expect(escape).toHaveBeenCalledTimes(1)
    wrapper.unmount()
  })

  it('still answers a press on a checkbox, which takes no typing', () => {
    const handler = vi.fn()
    const wrapper = mountShortcuts(handler)
    const checkbox = document.body.appendChild(Object.assign(document.createElement('input'), { type: 'checkbox' }))

    press({ key: 'n' }, checkbox)

    expect(handler).toHaveBeenCalledOnce()
    wrapper.unmount()
  })

  it('ignores presses inside an input', () => {
    const handler = vi.fn()
    const wrapper = mountShortcuts(handler)
    const input = document.body.appendChild(document.createElement('input'))

    press({ key: 'N' }, input)

    expect(handler).not.toHaveBeenCalled()
    wrapper.unmount()
  })
})
