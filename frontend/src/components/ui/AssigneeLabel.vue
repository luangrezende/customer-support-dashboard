<script setup lang="ts">
import UserAvatar from './UserAvatar.vue'

defineProps<{ name: string | null }>()
</script>

<template>
  <span v-if="name" class="inline-flex min-w-0 items-center gap-2 text-body text-ink" :title="name">
    <UserAvatar :name="name" />
    <span class="truncate">{{ name }}</span>
  </span>
  <span v-else class="inline-flex items-center gap-2 text-body text-ink-subtle">
    <UserAvatar :name="null" />
    Unassigned
  </span>
</template>
