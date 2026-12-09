<script setup lang="ts">
import { ChevronDown } from 'lucide-vue-next'
import { computed, useAttrs } from 'vue'

defineOptions({ inheritAttrs: false })

const model = defineModel<string>({ required: true })

// Layout classes size the wrapper (so the chevron follows); everything else belongs to the select.
const attrs = useAttrs()
const selectAttrs = computed(() => {
  const { class: _class, ...rest } = attrs
  return rest
})
</script>

<template>
  <div class="relative" :class="attrs.class">
    <select v-bind="selectAttrs" v-model="model" class="form-control appearance-none pr-9">
      <slot />
    </select>
    <ChevronDown class="pointer-events-none absolute top-1/2 right-3 size-4 -translate-y-1/2 text-slate-500" aria-hidden="true" />
  </div>
</template>
