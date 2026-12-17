<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { Info, RefreshCw, Settings2, SlidersHorizontal } from '@lucide/vue'
import { getStatus } from '@/api/client'
import type { ServerStatus } from '@/types'
import {
  Alert,
  AlertDescription,
  AlertTitle,
  Badge,
  Button,
  Card,
  CardContent,
  CardHeader,
  CardTitle,
  Skeleton
} from '@/components/ui'

const status = ref<ServerStatus | null>(null)
const loading = ref(true)
const error = ref('')

async function load() {
  loading.value = true
  error.value = ''
  try {
    status.value = await getStatus()
  } catch (e) {
    error.value = e instanceof Error ? e.message : 'Failed to load settings'
  } finally {
    loading.value = false
  }
}

onMounted(load)

function formatMode(mode: string) {
  const normalized = mode.toLowerCase()
  if (normalized === 'file' || normalized === 'files') {
    return 'File Server'
  }
  if (normalized === 'static') {
    return 'Static Website'
  }
  return mode
}
</script>

<template>
  <div class="grid gap-4 sm:gap-6">
    <Alert v-if="error" variant="destructive">
      <Info class="mt-0.5 size-5 shrink-0" aria-hidden="true" />
      <div class="min-w-0 flex-1">
        <AlertTitle>Could not load settings</AlertTitle>
        <AlertDescription class="mt-1">{{ error }}</AlertDescription>
        <Button variant="outline" size="sm" class="mt-3" @click="load">
          <RefreshCw class="size-4" aria-hidden="true" />
          Try again
        </Button>
      </div>
    </Alert>

    <div v-else-if="loading || !status" class="grid gap-4 sm:gap-6 lg:grid-cols-2" aria-hidden="true">
      <Card v-for="index in 2" :key="index">
        <CardHeader>
          <Skeleton class="h-5 w-40" />
        </CardHeader>
        <CardContent class="grid gap-3">
          <Skeleton class="h-4 w-full" />
          <Skeleton class="h-4 w-5/6" />
          <Skeleton class="h-4 w-3/4" />
        </CardContent>
      </Card>
    </div>

    <template v-else>
      <div class="grid gap-4 sm:gap-6 lg:grid-cols-2">
        <Card>
          <CardHeader>
            <CardTitle>
              <SlidersHorizontal class="size-4 text-primary" aria-hidden="true" />
              Connection
            </CardTitle>
          </CardHeader>
          <CardContent>
            <dl class="divide-y divide-border text-sm">
              <div class="flex items-center justify-between gap-4 py-2.5 first:pt-0">
                <dt class="text-muted-foreground">Port</dt>
                <dd class="font-mono font-medium tabular-nums">{{ status.port }}</dd>
              </div>
              <div class="flex items-center justify-between gap-4 py-2.5">
                <dt class="text-muted-foreground">Host</dt>
                <dd class="min-w-0 break-all text-right font-mono">{{ status.host }}</dd>
              </div>
              <div class="flex items-start justify-between gap-4 py-2.5 last:pb-0">
                <dt class="shrink-0 text-muted-foreground">Shared root</dt>
                <dd class="min-w-0 break-all text-right font-mono text-xs">{{ status.root }}</dd>
              </div>
            </dl>
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle>
              <Settings2 class="size-4 text-primary" aria-hidden="true" />
              Serving behavior
            </CardTitle>
          </CardHeader>
          <CardContent>
            <dl class="divide-y divide-border text-sm">
              <div class="flex items-center justify-between gap-4 py-2.5 first:pt-0">
                <dt class="text-muted-foreground">Serving mode</dt>
                <dd><Badge>{{ formatMode(status.mode) }}</Badge></dd>
              </div>
              <div class="flex items-center justify-between gap-4 py-2.5">
                <dt class="text-muted-foreground">Watch</dt>
                <dd>
                  <Badge :variant="status.watch ? 'success' : 'secondary'">
                    {{ status.watch ? 'Enabled' : 'Disabled' }}
                  </Badge>
                </dd>
              </div>
              <div class="flex items-center justify-between gap-4 py-2.5">
                <dt class="text-muted-foreground">CSS hot reload</dt>
                <dd>
                  <Badge :variant="status.cssHotReload ? 'success' : 'secondary'">
                    {{ status.cssHotReload ? 'Enabled' : 'Disabled' }}
                  </Badge>
                </dd>
              </div>
              <div class="flex items-center justify-between gap-4 py-2.5">
                <dt class="text-muted-foreground">File download</dt>
                <dd>
                  <Badge :variant="status.features?.download ? 'success' : 'secondary'">
                    {{ status.features?.download ? 'Enabled' : 'Disabled' }}
                  </Badge>
                </dd>
              </div>
              <div class="flex items-center justify-between gap-4 py-2.5">
                <dt class="text-muted-foreground">File details</dt>
                <dd>
                  <Badge :variant="status.features?.details ? 'success' : 'secondary'">
                    {{ status.features?.details ? 'Enabled' : 'Disabled' }}
                  </Badge>
                </dd>
              </div>
              <div class="flex items-center justify-between gap-4 py-2.5">
                <dt class="text-muted-foreground">File upload</dt>
                <dd>
                  <Badge :variant="status.features?.upload ? 'success' : 'secondary'">
                    {{ status.features?.upload ? 'Enabled' : 'Disabled' }}
                  </Badge>
                </dd>
              </div>
              <div class="flex items-center justify-between gap-4 py-2.5 last:pb-0">
                <dt class="text-muted-foreground">Create folder</dt>
                <dd>
                  <Badge :variant="status.features?.createFolder ? 'success' : 'secondary'">
                    {{ status.features?.createFolder ? 'Enabled' : 'Disabled' }}
                  </Badge>
                </dd>
              </div>
            </dl>
          </CardContent>
        </Card>
      </div>

      <Alert>
        <Info class="mt-0.5 size-5 shrink-0 text-primary" aria-hidden="true" />
        <div class="min-w-0 flex-1">
          <AlertTitle>Read-only settings</AlertTitle>
          <AlertDescription class="mt-1">
            Settings are read-only in the dashboard. Restart LiveServer with different CLI options, or edit the FileServer section in appsettings.json, to change these values.
          </AlertDescription>
        </div>
      </Alert>
    </template>
  </div>
</template>
