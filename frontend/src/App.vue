<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import Header from '@/components/layout/Header.vue'
import Sidebar from '@/components/layout/Sidebar.vue'

const route = useRoute()

const collapsed = ref(false)
const mobileOpen = ref(false)

function toggleSidebar() {
  collapsed.value = !collapsed.value
}

function openMobile() {
  mobileOpen.value = true
}

function closeMobile() {
  mobileOpen.value = false
}

function onKeydown(event: KeyboardEvent) {
  if (event.key === 'Escape') {
    closeMobile()
  }
}

watch(mobileOpen, (open) => {
  document.body.style.overflow = open ? 'hidden' : ''
})

watch(() => route.fullPath, () => {
  closeMobile()
})

onMounted(() => document.addEventListener('keydown', onKeydown))

onBeforeUnmount(() => {
  document.removeEventListener('keydown', onKeydown)
  document.body.style.overflow = ''
})
</script>

<template>
  <div class="flex min-h-dvh bg-background text-foreground">
    <a
      href="#main-content"
      class="sr-only focus:not-sr-only focus:fixed focus:left-4 focus:top-4 focus:z-[60] focus:rounded-md focus:bg-card focus:px-4 focus:py-2 focus:text-sm focus:font-medium focus:text-foreground focus:outline-none focus:ring-2 focus:ring-ring">
      Skip to content
    </a>

    <div class="sticky top-0 hidden h-dvh shrink-0 lg:flex">
      <Sidebar :collapsed="collapsed" />
    </div>

    <div v-if="mobileOpen" class="fixed inset-0 z-40 lg:hidden">
      <div
        class="absolute inset-0 bg-slate-950/60 backdrop-blur-sm"
        aria-hidden="true"
        @click="closeMobile" />
      <div class="relative z-50 h-full w-64 max-w-[85vw]">
        <Sidebar mobile @close="closeMobile" />
      </div>
    </div>

    <div class="flex min-w-0 flex-1 flex-col">
      <Header
        :collapsed="collapsed"
        @toggle-sidebar="toggleSidebar"
        @open-mobile-sidebar="openMobile" />
      <main id="main-content" class="mx-auto w-full max-w-7xl flex-1 p-4 sm:p-6 lg:p-8">
        <router-view />
      </main>
    </div>
  </div>
</template>
