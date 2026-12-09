<script setup lang="ts">
import { UserRound } from 'lucide-vue-next'
import { computed } from 'vue'

const props = defineProps<{ name: string | null }>()

const initials = computed(() =>
  (props.name ?? '')
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase())
    .join(''),
)
</script>

<template>
  <span v-if="name" class="inline-flex min-w-0 items-center gap-2 text-sm text-slate-800">
    <span
      class="grid size-6 shrink-0 place-items-center rounded-full bg-slate-200 text-[10px] font-semibold text-slate-700"
      aria-hidden="true"
    >
      {{ initials }}
    </span>
    <span class="truncate">{{ name }}</span>
  </span>
  <span v-else class="inline-flex items-center gap-2 text-sm text-slate-600">
    <span
      class="grid size-6 shrink-0 place-items-center rounded-full border border-dashed border-slate-400"
      aria-hidden="true"
    >
      <UserRound class="size-3.5" />
    </span>
    Unassigned
  </span>
</template>
