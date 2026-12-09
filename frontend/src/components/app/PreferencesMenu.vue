<script setup lang="ts">
import { Keyboard } from 'lucide-vue-next'
import { storeToRefs } from 'pinia'
import { computed, useId, useTemplateRef } from 'vue'
import BaseCheckbox from '@/components/ui/BaseCheckbox.vue'
import IconButton from '@/components/ui/IconButton.vue'
import { useFittedPanel, usePopover } from '@/composables/usePopover'
import { AUTO_REFRESH_MS } from '@/composables/useAutoRefresh'
import { usePreferencesStore } from '@/stores/preferences'

const preferences = usePreferencesStore()
const { shortcutsEnabled, autoRefreshPaused } = storeToRefs(preferences)

const root = useTemplateRef<HTMLElement>('root')
const trigger = useTemplateRef<InstanceType<typeof IconButton>>('trigger')
const panel = useTemplateRef<HTMLElement>('panel')
const panelId = useId()

const { open, onFocusOut, onEscape } = usePopover(
  root,
  () => (trigger.value?.$el as HTMLElement | undefined) ?? null,
  async () => {
    if (await place()) panel.value?.querySelector<HTMLElement>('input')?.focus()
  },
)
// On a phone the button sits near the left edge, so the panel is nudged back onto the screen.
const { positionClass, positionStyle, place } = useFittedPanel(open, () => root.value, panel, () => ({ align: 'end' }))

const refreshing = computed({
  get: () => !autoRefreshPaused.value,
  set: (on: boolean) => preferences.setAutoRefreshPaused(!on),
})
const shortcuts = computed({
  get: () => shortcutsEnabled.value,
  set: (on: boolean) => preferences.setShortcutsEnabled(on),
})

const SHORTCUTS = [
  { keys: ['/'], action: 'Focus search', single: true },
  { keys: ['N'], action: 'New ticket', single: true },
  { keys: ['Esc'], action: 'Close a dialog or the drawer, clear the selection', single: false },
  { keys: ['Ctrl', 'Enter'], action: 'Post the comment you are writing', single: false },
]
</script>

<template>
  <div ref="root" class="relative" @keydown.esc="onEscape" @focusout="onFocusOut">
    <IconButton
      ref="trigger"
      label="Shortcuts and refresh"
      aria-haspopup="dialog"
      :aria-expanded="open"
      :aria-controls="panelId"
      @click="open = !open"
    >
      <Keyboard class="size-4" aria-hidden="true" />
    </IconButton>
    <div
      v-show="open"
      :id="panelId"
      ref="panel"
      tabindex="-1"
      role="dialog"
      aria-label="Shortcuts and refresh"
      class="z-30 w-[min(20rem,calc(100vw-2rem))] overflow-y-auto rounded-panel border border-line bg-surface p-3 shadow-overlay"
      :class="positionClass"
      :style="positionStyle"
    >
      <h2 class="text-body font-semibold text-ink">Keyboard shortcuts</h2>
      <BaseCheckbox v-model="shortcuts" label="Single-key shortcuts" />
      <dl class="mt-1 space-y-1.5 text-body">
        <div v-for="shortcut in SHORTCUTS" :key="shortcut.action" class="flex items-start gap-3">
          <dt class="flex w-20 shrink-0 gap-1">
            <kbd v-for="key in shortcut.keys" :key="key" class="kbd">{{ key }}</kbd>
          </dt>
          <dd :class="shortcut.single && !shortcutsEnabled ? 'text-ink-subtle line-through' : 'text-ink-muted'">
            {{ shortcut.action }}
            <span v-if="shortcut.single && !shortcutsEnabled" class="sr-only">(turned off)</span>
          </dd>
        </div>
      </dl>

      <h2 class="mt-3 border-t border-line pt-3 text-body font-semibold text-ink">Auto-refresh</h2>
      <BaseCheckbox v-model="refreshing" :label="`Refresh the list every ${AUTO_REFRESH_MS / 1000} seconds`" />
      <p class="text-label text-ink-subtle">
        {{ refreshing ? 'Numbers update on their own while this tab is open.' : 'Paused: numbers stay as they are until you turn this back on.' }}
      </p>
    </div>
  </div>
</template>
