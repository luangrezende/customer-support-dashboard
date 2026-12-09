import { describe, expect, it } from 'vitest'
import TicketDrawer from '@/components/detail/TicketDrawer.vue'
import { router } from './index'

describe('router', () => {
  it('opens a ticket deep link in the drawer route with a numeric id', async () => {
    await router.push('/tickets/1030?status=Open')
    const route = router.currentRoute.value
    const drawer = route.matched.at(-1)
    const props = drawer?.props.default

    expect(route.name).toBe('ticket')
    expect(route.query.status).toBe('Open')
    expect(drawer?.components?.default).toBe(TicketDrawer)
    expect(typeof props === 'function' ? props(route) : props).toEqual({ id: 1030 })
  })

  it('sends a non-numeric ticket id back to the list', async () => {
    await router.push('/tickets/abc')

    expect(router.currentRoute.value.fullPath).toBe('/')
  })
})
