import { createPinia } from 'pinia'
import { createApp } from 'vue'
import { setActorResolver } from '@/api/http'
import { router } from '@/router'
import { useSessionStore } from '@/stores/session'
import App from './App.vue'
import '@fontsource-variable/inter/opsz.css'
import './style.css'

const app = createApp(App)
app.use(createPinia())
app.use(router)

const session = useSessionStore()
setActorResolver(() => session.currentUser)

app.mount('#app')
