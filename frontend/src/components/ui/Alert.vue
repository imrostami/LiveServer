<script setup lang="ts">
withDefaults(defineProps<{
  variant?: 'default' | 'destructive'
}>(), {
  variant: 'default'
})
</script>

<template>
  <div
    role="alert"
    :class="[
      'flex w-full items-start gap-3 rounded-lg border p-4 text-sm',
      variant === 'destructive'
        ? 'border-destructive/40 bg-destructive/10 text-destructive'
        : 'border-border bg-card text-card-foreground'
    ]">
    <slot />
  </div>
</template>
