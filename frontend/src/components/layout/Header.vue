<script setup lang="ts">
import { computed } from 'vue'
import { useRoute } from 'vue-router'
import { Menu, Moon, PanelLeft, PanelLeftClose, Sun } from '@lucide/vue'
import { useTheme } from '@/composables/useTheme'
import Button from '@/components/ui/Button.vue'

const props = defineProps<{
  collapsed: boolean
}>()

const emit = defineEmits<{
  (e: 'toggle-sidebar'): void
  (e: 'open-mobile-sidebar'): void
}>()

const route = useRoute()
const { theme, toggle } = useTheme()

const title = computed(() => (route.meta.title as string | undefined) ?? 'LiveServer')
const subtitle = computed(() => (route.meta.subtitle as string | undefined) ?? '')
</script>

<template>
  <header
    class="sticky top-0 z-30 flex h-16 items-center justify-between gap-3 border-b border-border bg-background/85 px-4 backdrop-blur supports-[backdrop-filter]:bg-background/75 sm:px-6 lg:px-8">
    <div class="flex min-w-0 items-center gap-2 sm:gap-3">
      <div class="lg:hidden">
        <Button
          variant="ghost"
          size="icon"
          aria-label="Open navigation menu"
          @click="emit('open-mobile-sidebar')">
          <Menu class="size-5" aria-hidden="true" />
        </Button>
      </div>
      <div class="hidden lg:block">
        <Button
          variant="ghost"
          size="icon"
          :aria-label="props.collapsed ? 'Expand sidebar' : 'Collapse sidebar'"
          :title="props.collapsed ? 'Expand sidebar' : 'Collapse sidebar'"
          @click="emit('toggle-sidebar')">
          <component :is="props.collapsed ? PanelLeft : PanelLeftClose" class="size-5" aria-hidden="true" />
        </Button>
      </div>
      <div class="min-w-0">
        <h1 class="truncate text-base font-semibold sm:text-lg">{{ title }}</h1>
        <p v-if="subtitle" class="hidden truncate text-xs text-muted-foreground sm:block">{{ subtitle }}</p>
      </div>
    </div>

    <div class="flex shrink-0 items-center gap-2">
      <Button
        variant="outline"
        size="icon"
        :aria-label="theme === 'dark' ? 'Switch to light theme' : 'Switch to dark theme'"
        :title="theme === 'dark' ? 'Switch to light theme' : 'Switch to dark theme'"
        @click="toggle">
        <component :is="theme === 'dark' ? Sun : Moon" class="size-5" aria-hidden="true" />
      </Button>
    </div>
  </header>
</template>
