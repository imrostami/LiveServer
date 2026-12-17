<script setup lang="ts">
import { ref } from 'vue'

const model = defineModel<string>({ default: '' })
const inputRef = ref<HTMLInputElement | null>(null)

withDefaults(defineProps<{
  type?: string
}>(), {
  type: 'text'
})

defineExpose({
  focus: () => inputRef.value?.focus()
})
</script>

<template>
  <input
    ref="inputRef"
    v-model="model"
    :type="type"
    class="flex h-11 w-full rounded-md border border-input bg-background px-3 text-sm text-foreground shadow-none transition-colors duration-150 placeholder:text-muted-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background disabled:cursor-not-allowed disabled:opacity-50 sm:h-10" />
</template>
