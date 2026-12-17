<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { Clock, Cpu, Globe, Info, Monitor, RefreshCw, Tag } from '@lucide/vue'
import { getInfo } from '@/api/client'
import type { ServerInfo } from '@/types'
import {
  Alert,
  AlertDescription,
  AlertTitle,
  Button,
  Card,
  CardContent,
  CardHeader,
  CardTitle,
  Skeleton
} from '@/components/ui'

const info = ref<ServerInfo | null>(null)
const loading = ref(true)
const error = ref('')

async function load() {
  loading.value = true
  error.value = ''
  try {
    info.value = await getInfo()
  } catch (e) {
    error.value = e instanceof Error ? e.message : 'Failed to load info'
  } finally {
    loading.value = false
  }
}

onMounted(load)

function formatUptime(seconds: number) {
  if (seconds < 60) {
    return seconds + 's'
  }
  const days = Math.floor(seconds / 86400)
  const hours = Math.floor((seconds % 86400) / 3600)
  const minutes = Math.floor((seconds % 3600) / 60)
  if (days > 0) {
    return days + 'd ' + hours + 'h'
  }
  if (hours > 0) {
    return hours + 'h ' + minutes + 'm'
  }
  return minutes + 'm ' + (seconds % 60) + 's'
}
</script>

<template>
  <div class="grid gap-4 sm:gap-6">
    <Alert v-if="error" variant="destructive">
      <Info class="mt-0.5 size-5 shrink-0" aria-hidden="true" />
      <div class="min-w-0 flex-1">
        <AlertTitle>Could not load server info</AlertTitle>
        <AlertDescription class="mt-1">{{ error }}</AlertDescription>
        <Button variant="outline" size="sm" class="mt-3" @click="load">
          <RefreshCw class="size-4" aria-hidden="true" />
          Try again
        </Button>
      </div>
    </Alert>

    <div
      v-else-if="loading || !info"
      class="grid gap-4 sm:grid-cols-2 sm:gap-6 xl:grid-cols-4"
      aria-hidden="true">
      <div v-for="index in 4" :key="index" class="rounded-xl border border-border bg-card p-4 sm:p-5">
        <Skeleton class="h-4 w-24" />
        <Skeleton class="mt-3 h-6 w-3/4" />
      </div>
    </div>

    <template v-else>
      <dl class="grid gap-4 sm:grid-cols-2 sm:gap-6 xl:grid-cols-4">
        <div class="rounded-xl border border-border bg-card p-4 sm:p-5">
          <dt class="flex items-center gap-2 text-xs font-medium uppercase tracking-wide text-muted-foreground">
            <Tag class="size-4 text-primary" aria-hidden="true" />
            Version
          </dt>
          <dd class="mt-2 break-words font-mono text-base font-semibold leading-snug">{{ info.version }}</dd>
        </div>
        <div class="rounded-xl border border-border bg-card p-4 sm:p-5">
          <dt class="flex items-center gap-2 text-xs font-medium uppercase tracking-wide text-muted-foreground">
            <Cpu class="size-4 text-primary" aria-hidden="true" />
            .NET runtime
          </dt>
          <dd class="mt-2 break-words text-sm font-medium leading-relaxed">{{ info.runtime }}</dd>
        </div>
        <div class="rounded-xl border border-border bg-card p-4 sm:p-5">
          <dt class="flex items-center gap-2 text-xs font-medium uppercase tracking-wide text-muted-foreground">
            <Monitor class="size-4 text-primary" aria-hidden="true" />
            Operating system
          </dt>
          <dd class="mt-2 break-words text-sm font-medium leading-relaxed">{{ info.os }}</dd>
        </div>
        <div class="rounded-xl border border-border bg-card p-4 sm:p-5">
          <dt class="flex items-center gap-2 text-xs font-medium uppercase tracking-wide text-muted-foreground">
            <Clock class="size-4 text-primary" aria-hidden="true" />
            Uptime
          </dt>
          <dd class="mt-2 text-base font-semibold tabular-nums leading-snug">{{ formatUptime(info.uptimeSeconds) }}</dd>
        </div>
      </dl>

      <Card>
        <CardHeader>
          <CardTitle>
            <Globe class="size-4 text-primary" aria-hidden="true" />
            Network access
          </CardTitle>
        </CardHeader>
        <CardContent>
          <dl class="divide-y divide-border text-sm">
            <div class="flex items-start justify-between gap-4 py-2.5 first:pt-0">
              <dt class="shrink-0 text-muted-foreground">Local URL</dt>
              <dd class="min-w-0 break-all text-right">
                <a
                  :href="info.localUrl"
                  target="_blank"
                  rel="noreferrer"
                  class="font-medium text-primary underline-offset-4 hover:underline focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring">
                  {{ info.localUrl }}
                </a>
              </dd>
            </div>
            <div v-if="info.networkUrls.length" class="flex items-start justify-between gap-4 py-2.5 last:pb-0">
              <dt class="shrink-0 text-muted-foreground">Network URLs</dt>
              <dd class="min-w-0 text-right">
                <ul class="grid gap-1 font-mono text-xs">
                  <li v-for="url in info.networkUrls" :key="url" class="break-all">{{ url }}</li>
                </ul>
              </dd>
            </div>
          </dl>
        </CardContent>
      </Card>
    </template>
  </div>
</template>
