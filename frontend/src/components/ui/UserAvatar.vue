<script setup lang="ts">
import { computed } from 'vue'

const { name, size = 'md' } = defineProps<{
  /** `null` draws the dashed "nobody" circle. */
  name: string | null
  size?: 'sm' | 'md'
}>()

// Low-chroma background/foreground pairs; every foreground is above 7:1 on its background.
const TINTS = [
  ['#e3eef0', '#1f4f5a'],
  ['#e7ede3', '#3a5233'],
  ['#f2eadd', '#654a25'],
  ['#f4e6e0', '#76392a'],
  ['#ebe7f2', '#4b4063'],
  ['#e3e8ef', '#364660'],
] as const

const initials = computed(() =>
  (name ?? '')
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase())
    .join(''),
)

const tint = computed(() => {
  let hash = 0
  for (const char of name ?? '') hash = (hash * 31 + char.charCodeAt(0)) >>> 0
  const [background, color] = TINTS[hash % TINTS.length] ?? TINTS[0]
  return { background, color }
})
</script>

<template>
  <span
    v-if="name"
    class="grid shrink-0 place-items-center rounded-full font-semibold tracking-tight"
    :class="size === 'sm' ? 'size-5 text-[0.5625rem]' : 'size-6 text-[0.625rem]'"
    :style="{ backgroundColor: tint.background, color: tint.color }"
    aria-hidden="true"
  >
    {{ initials }}
  </span>
  <span
    v-else
    class="shrink-0 rounded-full border border-dashed border-ink-faint"
    :class="size === 'sm' ? 'size-5' : 'size-6'"
    aria-hidden="true"
  />
</template>
