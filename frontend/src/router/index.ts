import { createRouter, createWebHistory } from 'vue-router'
import TicketDrawer from '@/components/detail/TicketDrawer.vue'
import TicketsView from '@/views/TicketsView.vue'

export const router = createRouter({
  history: createWebHistory(),
  routes: [
    {
      path: '/',
      name: 'tickets',
      component: TicketsView,
      children: [
        {
          path: 'tickets/:id(\\d+)',
          name: 'ticket',
          component: TicketDrawer,
          props: (route) => ({ id: Number(route.params.id) }),
        },
      ],
    },
    { path: '/:pathMatch(.*)*', redirect: '/' },
  ],
})
