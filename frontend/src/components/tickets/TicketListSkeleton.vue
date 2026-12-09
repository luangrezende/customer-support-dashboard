<script setup lang="ts">
const ROWS = 8
</script>

<template>
  <!-- Same row height and columns as the table (cards below lg), so nothing jumps when rows arrive. -->
  <div role="status">
    <span class="sr-only">Loading tickets</span>
    <div
      v-for="row in ROWS"
      :key="row"
      class="flex h-20 items-center gap-3 border-b border-line px-3 last:border-b-0 motion-safe:animate-pulse lg:h-14 lg:gap-0 lg:px-0"
      aria-hidden="true"
    >
      <span class="flex w-10 shrink-0 justify-center lg:pl-2"><span class="size-4 rounded-[0.25rem] bg-line" /></span>
      <span class="hidden w-32 shrink-0 px-3 lg:block xl:w-34"><span class="block h-1 w-12 rounded-full bg-line" /></span>
      <span class="flex min-w-0 flex-1 flex-col gap-2 lg:px-3">
        <span class="h-3 rounded bg-line" :style="{ width: `${40 + ((row * 17) % 35)}%` }" />
        <span class="h-2.5 w-40 max-w-full rounded bg-sunken" />
      </span>
      <span class="hidden w-30 shrink-0 px-3 lg:block xl:w-32"><span class="block h-3 w-20 rounded bg-sunken" /></span>
      <span class="hidden w-24 shrink-0 px-3 lg:block xl:w-26"><span class="block h-3 w-14 rounded bg-sunken" /></span>
      <span class="hidden w-36 shrink-0 items-center gap-2 px-3 lg:flex xl:w-42">
        <span class="size-6 shrink-0 rounded-full bg-sunken" /><span class="h-3 w-20 rounded bg-sunken" />
      </span>
      <span class="hidden w-22 shrink-0 px-3 lg:block xl:w-24"><span class="block h-3 w-12 rounded bg-sunken" /></span>
      <span class="hidden w-12 shrink-0 lg:block" />
    </div>
  </div>
</template>
