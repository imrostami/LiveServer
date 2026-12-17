<script setup lang="ts">
withDefaults(defineProps<{
  variant?: 'default' | 'secondary' | 'destructive' | 'outline' | 'success'
}>(), {
  variant: 'default'
})
</script>

<template>
  <span
    :class="[
      'inline-flex items-center gap-1 whitespace-nowrap rounded-full border px-2.5 py-0.5 text-xs font-medium',
      variant === 'default' && 'border-transparent bg-primary/10 text-primary',
      variant === 'secondary' && 'border-transparent bg-secondary text-secondary-foreground',
      variant === 'destructive' && 'border-transparent bg-destructive/10 text-destructive',
      variant === 'outline' && 'border-border text-foreground',
      variant === 'success' && 'border-transparent bg-success/10 text-success'
    ]">
    <slot />
  </span>
</template>
