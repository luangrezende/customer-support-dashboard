import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { DEFAULT_ACTOR } from '@/api/http'
import { teamApi } from '@/api/team'
import { useToastStore } from './toasts'

const STORAGE_KEY = 'supportdesk.currentUser'

export const useSessionStore = defineStore('session', () => {
  const currentUser = ref(readStoredUser() ?? DEFAULT_ACTOR)
  const team = ref<string[]>([])

  /** Everyone the mock login can act as: the manager plus the team. */
  const people = computed(() => [DEFAULT_ACTOR, ...team.value.filter((name) => name !== DEFAULT_ACTOR)])

  function setCurrentUser(name: string): void {
    currentUser.value = name
    try {
      localStorage.setItem(STORAGE_KEY, name)
    } catch {
      // Storage can be unavailable (private mode, quota); the choice then lasts for this tab only.
    }
  }

  async function loadTeam(): Promise<void> {
    try {
      team.value = await teamApi.list()
      if (!people.value.includes(currentUser.value)) setCurrentUser(DEFAULT_ACTOR)
    } catch {
      useToastStore().error('Could not load the team. Assignee options are unavailable for now.')
    }
  }

  return { currentUser, team, people, setCurrentUser, loadTeam }
})

function readStoredUser(): string | null {
  try {
    return localStorage.getItem(STORAGE_KEY)?.trim() || null
  } catch {
    return null
  }
}
