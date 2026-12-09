<script setup lang="ts">
const ROWS = 8
</script>

<template>
  <div role="status" class="divide-y divide-slate-100">
    <span class="sr-only">Loading tickets</span>
    <div v-for="row in ROWS" :key="row" class="flex items-center gap-4 px-4 py-4 motion-safe:animate-pulse" aria-hidden="true">
      <span class="size-4 rounded bg-slate-200" />
      <span class="h-3 w-12 rounded bg-slate-200" />
      <span class="flex flex-1 flex-col gap-2">
        <span class="h-3 rounded bg-slate-200" :style="{ width: `${40 + ((row * 17) % 35)}%` }" />
        <span class="h-2.5 w-32 rounded bg-slate-100" />
      </span>
      <span class="hidden h-5 w-20 rounded-full bg-slate-100 md:block" />
      <span class="hidden h-3 w-14 rounded bg-slate-100 md:block" />
      <span class="hidden h-3 w-24 rounded bg-slate-100 lg:block" />
    </div>
  </div>
</template>
