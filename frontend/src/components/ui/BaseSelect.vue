<script setup lang="ts" generic="T extends string">
import { ChevronDown } from 'lucide-vue-next'
import { computed, useAttrs } from 'vue'

defineOptions({ inheritAttrs: false })

const model = defineModel<T>({ required: true })

// Layout classes size the wrapper (so the chevron follows); everything else belongs to the select.
const attrs = useAttrs()
const selectAttrs = computed(() => {
  const { class: _class, ...rest } = attrs
  return rest
})
</script>

<template>
  <div class="relative" :class="attrs.class">
    <select v-bind="selectAttrs" v-model="model" class="form-control appearance-none pr-8">
      <slot />
    </select>
    <ChevronDown class="pointer-events-none absolute top-1/2 right-2.5 size-3.5 -translate-y-1/2 text-ink-faint" aria-hidden="true" />
  </div>
</template>
