import { nextTick } from 'vue'

/** Moves focus to the first field marked invalid, after the error messages have rendered. */
export async function focusFirstInvalid(root: HTMLElement | null | undefined): Promise<void> {
  await nextTick()
  root?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus()
}
