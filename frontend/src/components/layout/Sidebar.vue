<script setup lang="ts">
import { computed } from 'vue'
import { FolderOpen, Info, LayoutDashboard, Server, Settings, X } from '@lucide/vue'

const props = withDefaults(defineProps<{
  collapsed?: boolean
  mobile?: boolean
}>(), {
  collapsed: false,
  mobile: false
})

const emit = defineEmits<{
  (e: 'close'): void
}>()

const items = [
  { title: 'Overview', path: '/', icon: LayoutDashboard },
  { title: 'Files', path: '/files', icon: FolderOpen },
  { title: 'Settings', path: '/settings', icon: Settings },
  { title: 'About', path: '/about', icon: Info }
]

const isCollapsed = computed(() => props.collapsed && !props.mobile)

function handleNavigate(navigate: (event?: MouseEvent) => unknown, event: MouseEvent) {
  navigate(event)
  emit('close')
}
</script>

<template>
  <aside
    :class="[
      'flex h-full flex-col border-r border-border bg-card text-card-foreground',
      isCollapsed ? 'w-[4.5rem]' : 'w-64'
    ]"
    aria-label="Primary navigation">
    <div
      :class="[
        'flex h-16 shrink-0 items-center border-b border-border',
        isCollapsed ? 'justify-center px-2' : 'justify-between gap-2 px-4'
      ]">
      <router-link
        to="/"
        class="flex min-w-0 items-center gap-3 rounded-md focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 focus-visible:ring-offset-card"
        aria-label="LiveServer dashboard home"
        @click="emit('close')">
        <span class="flex size-9 shrink-0 items-center justify-center rounded-lg bg-primary/10 text-primary">
          <Server class="size-5" aria-hidden="true" />
        </span>
        <span v-if="!isCollapsed" class="flex min-w-0 flex-col">
          <span class="truncate text-sm font-semibold leading-tight">LiveServer</span>
          <span class="truncate text-xs text-muted-foreground">Management</span>
        </span>
      </router-link>
      <button
        v-if="mobile"
        type="button"
        class="inline-flex size-11 shrink-0 items-center justify-center rounded-md text-muted-foreground transition-colors hover:bg-accent hover:text-accent-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
        aria-label="Close navigation menu"
        @click="emit('close')">
        <X class="size-5" aria-hidden="true" />
      </button>
    </div>

    <nav class="flex-1 space-y-1 overflow-y-auto p-3" aria-label="Dashboard sections">
      <router-link
        v-for="item in items"
        :key="item.path"
        v-slot="{ href, navigate, isActive }"
        :to="item.path"
        custom>
        <a
          :href="href"
          :title="isCollapsed ? item.title : undefined"
          :aria-current="isActive ? 'page' : undefined"
          :class="[
            'flex h-11 items-center gap-3 rounded-lg px-3 text-sm font-medium transition-colors duration-150 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 focus-visible:ring-offset-card',
            isCollapsed && 'justify-center px-0',
            isActive
              ? 'bg-accent text-accent-foreground'
              : 'text-muted-foreground hover:bg-accent hover:text-accent-foreground'
          ]"
          @click="handleNavigate(navigate, $event)">
          <component :is="item.icon" class="size-5 shrink-0" aria-hidden="true" />
          <span v-if="!isCollapsed" class="truncate">{{ item.title }}</span>
        </a>
      </router-link>
    </nav>

    <div v-if="!isCollapsed" class="shrink-0 border-t border-border px-4 py-3">
      <p class="text-xs leading-relaxed text-muted-foreground">Read-only server dashboard</p>
    </div>
  </aside>
</template>
