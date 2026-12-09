<script setup lang="ts">
import { ChevronDown } from 'lucide-vue-next'
import { computed } from 'vue'
import BaseButton from '@/components/ui/BaseButton.vue'
import UserAvatar from '@/components/ui/UserAvatar.vue'
import { usePreferencesStore } from '@/stores/preferences'
import PreferencesMenu from './PreferencesMenu.vue'

defineProps<{ people: string[] }>()

const currentUser = defineModel<string>('currentUser', { required: true })
const emit = defineEmits<{ newTicket: [] }>()

const preferences = usePreferencesStore()
const firstName = computed(() => currentUser.value.split(/\s+/)[0] ?? currentUser.value)
</script>

<template>
  <header class="sticky top-0 z-10 border-b border-line bg-surface">
    <div class="mx-auto flex h-12 max-w-[1440px] items-center gap-2 px-4 sm:gap-3 sm:px-6">
      <a href="/" class="mr-auto flex items-center gap-2 rounded-control text-ink">
        <!-- The mark is a small SLA runway: a window partly used. -->
        <svg viewBox="0 0 24 24" class="size-6" aria-hidden="true">
          <rect width="24" height="24" rx="6" fill="var(--color-ink)" />
          <rect x="6" y="8" width="12" height="2.5" rx="1.25" fill="#fff" fill-opacity="0.35" />
          <rect x="6" y="8" width="7.5" height="2.5" rx="1.25" fill="#fff" />
          <rect x="6" y="13.5" width="12" height="2.5" rx="1.25" fill="#fff" fill-opacity="0.35" />
          <rect x="6" y="13.5" width="4" height="2.5" rx="1.25" fill="#fff" />
        </svg>
        <!-- Below sm the header holds the user picker and New ticket, so the name stays for screen readers only. -->
        <span class="text-title font-semibold tracking-tight whitespace-nowrap max-sm:sr-only">Support Desk</span>
      </a>

      <!-- Room for page status such as "Updated 2 min ago". -->
      <slot name="status" />

      <PreferencesMenu />

      <!--
        A native select keeps the platform picker on phones. Below sm it is drawn as avatar + first
        name (the select's own text is hidden); from sm up the full name shows. The full name stays
        in the control either way.
      -->
      <label class="relative inline-flex items-center rounded-control text-ink hover:bg-sunken" :title="`Acting as ${currentUser}`">
        <span class="sr-only">Acting as</span>
        <UserAvatar :name="currentUser" class="pointer-events-none absolute left-2" />
        <span
          class="pointer-events-none absolute left-10 max-w-[4.25rem] truncate text-body font-medium text-ink sm:hidden"
          aria-hidden="true"
        >
          {{ firstName }}
        </span>
        <select
          v-model="currentUser"
          class="min-h-control cursor-pointer appearance-none rounded-control bg-transparent pr-7 pl-10 text-body font-medium max-sm:w-[7.5rem] max-sm:text-transparent"
        >
          <option v-for="person in people" :key="person" :value="person" class="text-ink">{{ person }}</option>
        </select>
        <ChevronDown class="pointer-events-none absolute right-2 size-3.5 text-ink-faint" aria-hidden="true" />
      </label>

      <BaseButton
        variant="primary"
        :aria-keyshortcuts="preferences.shortcutsEnabled ? 'n' : undefined"
        :title="preferences.shortcutsEnabled ? 'New ticket (N)' : 'New ticket'"
        @click="emit('newTicket')"
      >
        New ticket
      </BaseButton>
    </div>
  </header>
</template>
