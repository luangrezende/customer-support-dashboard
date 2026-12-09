<script setup lang="ts">
import { Plus } from 'lucide-vue-next'
import BaseButton from '@/components/ui/BaseButton.vue'
import BaseSelect from '@/components/ui/BaseSelect.vue'

defineProps<{ people: string[] }>()

const currentUser = defineModel<string>('currentUser', { required: true })
const emit = defineEmits<{ newTicket: [] }>()
</script>

<template>
  <header class="sticky top-0 z-10 border-b border-slate-200 bg-white">
    <div class="mx-auto flex h-16 max-w-[1440px] items-center gap-3 px-4 sm:px-6">
      <a href="/" class="mr-auto flex items-center gap-2.5 rounded-md text-slate-900">
        <svg viewBox="0 0 32 32" class="size-7" aria-hidden="true">
          <rect width="32" height="32" rx="7" fill="#4f46e5" />
          <path d="M9 12.5h14M9 16.5h9M9 20.5h11" stroke="#fff" stroke-width="2.4" stroke-linecap="round" />
        </svg>
        <span class="text-base font-semibold tracking-tight">Support Desk</span>
      </a>

      <label class="flex items-center gap-2 text-sm text-slate-600">
        <span class="hidden md:inline">Acting as</span>
        <span class="sr-only md:hidden">Acting as</span>
        <BaseSelect v-model="currentUser" class="w-36 sm:w-48">
          <option v-for="person in people" :key="person" :value="person">{{ person }}</option>
        </BaseSelect>
      </label>

      <BaseButton variant="primary" aria-keyshortcuts="n" @click="emit('newTicket')">
        <Plus class="size-4" aria-hidden="true" />
        <span class="hidden sm:inline">New ticket</span>
        <span class="sr-only sm:hidden">New ticket</span>
        <kbd class="kbd hidden border-indigo-400 bg-indigo-500 text-indigo-50 lg:inline-flex" aria-hidden="true">N</kbd>
      </BaseButton>
    </div>
  </header>
</template>
