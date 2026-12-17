<script setup lang="ts">
import { computed, onBeforeUnmount, watch } from 'vue'
import { X } from '@lucide/vue'

const props = withDefaults(defineProps<{
  open: boolean
  title: string
  description?: string
  size?: 'sm' | 'md' | 'lg'
}>(), {
  size: 'md'
})

const emit = defineEmits<{
  (e: 'close'): void
}>()

const sizeClass = computed(() => {
  if (props.size === 'sm') {
    return 'sm:max-w-sm'
  }
  if (props.size === 'lg') {
    return 'sm:max-w-2xl'
  }
  return 'sm:max-w-lg'
})

function onKeydown(event: KeyboardEvent) {
  if (event.key === 'Escape') {
    emit('close')
  }
}

watch(
  () => props.open,
  (open) => {
    if (open) {
      document.addEventListener('keydown', onKeydown)
      document.body.style.overflow = 'hidden'
    } else {
      document.removeEventListener('keydown', onKeydown)
      document.body.style.overflow = ''
    }
  },
  { immediate: true }
)

onBeforeUnmount(() => {
  document.removeEventListener('keydown', onKeydown)
  document.body.style.overflow = ''
})
</script>

<template>
  <Teleport to="body">
    <div
      v-if="open"
      class="fixed inset-0 z-50 flex items-end justify-center sm:items-center sm:p-4"
      role="dialog"
      aria-modal="true"
      :aria-label="title">
      <div
        class="absolute inset-0 bg-black/60 backdrop-blur-sm"
        aria-hidden="true"
        @click="emit('close')" />
      <div
        :class="[
          'relative z-10 flex max-h-[90dvh] w-full flex-col overflow-hidden rounded-t-2xl border border-border bg-card text-card-foreground shadow-2xl sm:rounded-xl',
          sizeClass
        ]">
        <div class="flex items-start justify-between gap-4 border-b border-border px-4 py-3.5 sm:px-5">
          <div class="min-w-0">
            <h2 class="text-base font-semibold">{{ title }}</h2>
            <p v-if="description" class="mt-0.5 text-sm text-muted-foreground">
              {{ description }}
            </p>
          </div>
          <button
            type="button"
            class="-mr-1 flex size-9 shrink-0 items-center justify-center rounded-md text-muted-foreground transition-colors hover:bg-accent hover:text-accent-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
            aria-label="Close dialog"
            @click="emit('close')">
            <X class="size-5" aria-hidden="true" />
          </button>
        </div>
        <div class="min-h-0 flex-1 overflow-y-auto px-4 py-4 sm:px-5">
          <slot />
        </div>
        <div v-if="$slots.footer" class="border-t border-border px-4 py-3 sm:px-5">
          <slot name="footer" />
        </div>
      </div>
    </div>
  </Teleport>
</template>
