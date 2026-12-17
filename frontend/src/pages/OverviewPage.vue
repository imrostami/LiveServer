<script setup lang="ts">
import { computed, markRaw, onBeforeUnmount, onMounted, ref } from 'vue'
import {
  Activity,
  ArrowDownToLine,
  ArrowUpFromLine,
  Cpu,
  Gauge,
  Globe,
  Info,
  MemoryStick,
  RefreshCw
} from '@lucide/vue'
import { getInfo, getStatus, metricsStreamUrl } from '@/api/client'
import type { MetricsSample, ServerInfo, ServerStatus } from '@/types'
import Sparkline from '@/components/Sparkline.vue'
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
const info = ref<ServerInfo | null>(null)
const loading = ref(true)
const error = ref('')

const metrics = ref<MetricsSample[]>([])
const metricsLive = ref(false)
let metricsSource: EventSource | null = null

async function load() {
  loading.value = true
  error.value = ''
  try {
    const [statusResponse, infoResponse] = await Promise.all([getStatus(), getInfo()])
    status.value = statusResponse
    info.value = infoResponse
  } catch (e) {
    error.value = e instanceof Error ? e.message : 'Failed to load server status'
  } finally {
    loading.value = false
  }
}

function connectMetrics() {
  metricsSource?.close()
  const source = new EventSource(metricsStreamUrl)
  metricsSource = source

  source.onmessage = (event) => {
    try {
      const sample = JSON.parse(event.data) as MetricsSample
      metricsLive.value = true
      metrics.value = [...metrics.value.slice(-59), sample]
    } catch {
      // ignore malformed samples
    }
  }

  source.onerror = () => {
    metricsLive.value = false
  }
}

onMounted(() => {
  load()
  connectMetrics()
})

onBeforeUnmount(() => {
  metricsSource?.close()
  metricsSource = null
})

const latest = computed(() => metrics.value[metrics.value.length - 1] ?? null)

const tiles = computed(() => [
  {
    label: 'CPU',
    icon: markRaw(Cpu),
    color: '#3b82f6',
    floor: 5,
    value: latest.value ? latest.value.cpuPercent.toFixed(1) + '%' : '—',
    values: metrics.value.map((sample) => sample.cpuPercent)
  },
  {
    label: 'Memory',
    icon: markRaw(MemoryStick),
    color: '#8b5cf6',
    floor: 16,
    value: latest.value ? latest.value.memoryMb.toFixed(1) + ' MB' : '—',
    values: metrics.value.map((sample) => sample.memoryMb)
  },
  {
    label: 'Download',
    icon: markRaw(ArrowDownToLine),
    color: '#22c55e',
    floor: 1024,
    value: latest.value ? formatRate(latest.value.downloadBps) : '—',
    values: metrics.value.map((sample) => sample.downloadBps)
  },
  {
    label: 'Upload',
    icon: markRaw(ArrowUpFromLine),
    color: '#f59e0b',
    floor: 1024,
    value: latest.value ? formatRate(latest.value.uploadBps) : '—',
    values: metrics.value.map((sample) => sample.uploadBps)
  }
])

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

function formatRate(bytesPerSecond: number) {
  if (bytesPerSecond < 1024) {
    return Math.round(bytesPerSecond) + ' B/s'
  }
  if (bytesPerSecond < 1024 * 1024) {
    return (bytesPerSecond / 1024).toFixed(1) + ' KB/s'
  }
  return (bytesPerSecond / (1024 * 1024)).toFixed(2) + ' MB/s'
}
</script>

<template>
  <div class="grid gap-4 sm:gap-6">
    <Alert v-if="error" variant="destructive">
      <Info class="mt-0.5 size-5 shrink-0" aria-hidden="true" />
      <div class="min-w-0 flex-1">
        <AlertTitle>Could not load server status</AlertTitle>
        <AlertDescription class="mt-1">{{ error }}</AlertDescription>
        <Button variant="outline" size="sm" class="mt-3" @click="load">
          <RefreshCw class="size-4" aria-hidden="true" />
          Try again
        </Button>
      </div>
    </Alert>

    <div
      v-else-if="loading || !status || !info"
      class="grid gap-4 sm:grid-cols-2 sm:gap-6 xl:grid-cols-3"
      aria-hidden="true">
      <Card v-for="index in 3" :key="index">
        <CardHeader>
          <Skeleton class="h-5 w-36" />
        </CardHeader>
        <CardContent class="grid gap-3">
          <Skeleton class="h-4 w-full" />
          <Skeleton class="h-4 w-5/6" />
          <Skeleton class="h-4 w-4/6" />
          <Skeleton class="h-4 w-3/4" />
        </CardContent>
      </Card>
    </div>

    <div v-else class="grid gap-4 sm:grid-cols-2 sm:gap-6 xl:grid-cols-3">
      <Card>
        <CardHeader>
          <CardTitle>
            <Activity class="size-4 text-primary" aria-hidden="true" />
            Server status
          </CardTitle>
        </CardHeader>
        <CardContent>
          <dl class="divide-y divide-border text-sm">
            <div class="flex items-center justify-between gap-4 py-2.5 first:pt-0">
              <dt class="text-muted-foreground">Mode</dt>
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
            <div class="flex items-center justify-between gap-4 py-2.5 last:pb-0">
              <dt class="text-muted-foreground">Connected clients</dt>
              <dd class="font-medium tabular-nums">{{ status.clients }}</dd>
            </div>
          </dl>
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle>
            <Cpu class="size-4 text-primary" aria-hidden="true" />
            Server information
          </CardTitle>
        </CardHeader>
        <CardContent>
          <dl class="divide-y divide-border text-sm">
            <div class="flex items-center justify-between gap-4 py-2.5 first:pt-0">
              <dt class="shrink-0 text-muted-foreground">Version</dt>
              <dd class="min-w-0 break-all text-right font-mono text-xs font-medium">{{ info.version }}</dd>
            </div>
            <div class="flex items-start justify-between gap-4 py-2.5">
              <dt class="shrink-0 text-muted-foreground">Runtime</dt>
              <dd class="min-w-0 break-all text-right text-xs">{{ info.runtime }}</dd>
            </div>
            <div class="flex items-start justify-between gap-4 py-2.5">
              <dt class="shrink-0 text-muted-foreground">OS</dt>
              <dd class="min-w-0 break-all text-right text-xs">{{ info.os }}</dd>
            </div>
            <div class="flex items-center justify-between gap-4 py-2.5 last:pb-0">
              <dt class="text-muted-foreground">Uptime</dt>
              <dd class="font-medium tabular-nums">{{ formatUptime(info.uptimeSeconds) }}</dd>
            </div>
          </dl>
        </CardContent>
      </Card>

      <Card class="sm:col-span-2 xl:col-span-1">
        <CardHeader>
          <CardTitle>
            <Globe class="size-4 text-primary" aria-hidden="true" />
            Access
          </CardTitle>
        </CardHeader>
        <CardContent>
          <dl class="divide-y divide-border text-sm">
            <div class="flex items-start justify-between gap-4 py-2.5 first:pt-0">
              <dt class="shrink-0 text-muted-foreground">Shared root</dt>
              <dd class="min-w-0 break-all text-right font-mono text-xs">{{ status.root }}</dd>
            </div>
            <div class="flex items-center justify-between gap-4 py-2.5">
              <dt class="text-muted-foreground">Port</dt>
              <dd class="font-medium tabular-nums">{{ status.port }}</dd>
            </div>
            <div class="flex items-start justify-between gap-4 py-2.5">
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

      <Card class="sm:col-span-2 xl:col-span-3">
        <CardHeader>
          <div class="flex flex-wrap items-center justify-between gap-2">
            <CardTitle>
              <Gauge class="size-4 text-primary" aria-hidden="true" />
              Live system usage
            </CardTitle>
            <div class="flex items-center gap-2">
              <Badge :variant="metricsLive ? 'success' : 'secondary'">
                {{ metricsLive ? 'Live' : 'Connecting…' }}
              </Badge>
              <span class="text-xs text-muted-foreground">Last 60 seconds</span>
            </div>
          </div>
        </CardHeader>
        <CardContent>
          <div class="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
            <div
              v-for="tile in tiles"
              :key="tile.label"
              class="rounded-lg border border-border bg-background p-3">
              <div class="flex items-center justify-between gap-2">
                <span class="flex items-center gap-1.5 text-xs font-medium uppercase tracking-wide text-muted-foreground">
                  <component :is="tile.icon" class="size-3.5" :style="{ color: tile.color }" aria-hidden="true" />
                  {{ tile.label }}
                </span>
              </div>
              <p class="mt-2 text-xl font-semibold tabular-nums">{{ tile.value }}</p>
              <div class="mt-1.5">
                <Sparkline
                  :values="tile.values"
                  :color="tile.color"
                  :floor="tile.floor" />
              </div>
            </div>
          </div>
          <p class="mt-3 text-xs text-muted-foreground">
            Server process CPU and memory usage, plus file download and upload throughput.
          </p>
        </CardContent>
      </Card>
    </div>
  </div>
</template>
