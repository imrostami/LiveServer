<script setup lang="ts">
import { computed } from 'vue'
import { Download, File, FileText, Image } from '@lucide/vue'
import Modal from '@/components/Modal.vue'
import { Button } from '@/components/ui'
import { getDownloadUrl } from '@/api/client'
import type { FileEntryDto } from '@/types'

const props = defineProps<{
  entry: FileEntryDto | null
  downloadEnabled: boolean
}>()

const emit = defineEmits<{
  (e: 'close'): void
}>()

const extension = computed(() => {
  const name = props.entry?.name ?? ''
  const dot = name.lastIndexOf('.')
  return dot > 0 ? name.slice(dot + 1).toLowerCase() : ''
})

const icon = computed(() => {
  const ext = extension.value
  if (['png', 'jpg', 'jpeg', 'gif', 'svg', 'webp', 'ico', 'bmp', 'avif'].includes(ext)) {
    return Image
  }
  if (['txt', 'md', 'json', 'js', 'ts', 'css', 'html', 'xml', 'csv', 'map', 'yml', 'yaml'].includes(ext)) {
    return FileText
  }
  return File
})

const typeLabel = computed(() => {
  const ext = extension.value
  if (!ext) {
    return 'File'
  }
  return ext.toUpperCase() + ' file'
})

const location = computed(() => {
  const path = props.entry?.path ?? ''
  const slash = path.lastIndexOf('/')
  return slash > 0 ? path.slice(0, slash) : 'Root folder'
})

const downloadUrl = computed(() =>
  props.entry ? getDownloadUrl(props.entry.path) : ''
)

function formatSize(bytes: number) {
  if (bytes < 1024) {
    return bytes + ' B'
  }
  if (bytes < 1024 * 1024) {
    return (bytes / 1024).toFixed(1) + ' KB'
  }
  if (bytes < 1024 * 1024 * 1024) {
    return (bytes / (1024 * 1024)).toFixed(2) + ' MB'
  }
  return (bytes / (1024 * 1024 * 1024)).toFixed(2) + ' GB'
}

function formatDate(mtime: number) {
  return new Date(mtime).toLocaleString()
}
</script>

<template>
  <Modal
    :open="entry !== null"
    title="File details"
    size="md"
    @close="emit('close')">
    <div v-if="entry" class="grid gap-4">
      <div class="flex items-start gap-3 rounded-lg border border-border bg-background p-3">
        <span class="flex size-11 shrink-0 items-center justify-center rounded-lg bg-primary/10 text-primary">
          <component :is="icon" class="size-5" aria-hidden="true" />
        </span>
        <div class="min-w-0">
          <p class="break-all text-sm font-semibold">{{ entry.name }}</p>
          <p class="mt-0.5 text-xs text-muted-foreground">{{ typeLabel }}</p>
        </div>
      </div>

      <dl class="divide-y divide-border rounded-lg border border-border text-sm">
        <div class="flex items-start justify-between gap-4 px-3 py-2.5">
          <dt class="shrink-0 text-muted-foreground">Location</dt>
          <dd class="min-w-0 break-all text-right font-mono text-xs">{{ location }}</dd>
        </div>
        <div class="flex items-center justify-between gap-4 px-3 py-2.5">
          <dt class="text-muted-foreground">Size</dt>
          <dd class="font-medium tabular-nums">{{ formatSize(entry.size) }}</dd>
        </div>
        <div class="flex items-center justify-between gap-4 px-3 py-2.5">
          <dt class="text-muted-foreground">Modified</dt>
          <dd class="text-right tabular-nums">{{ formatDate(entry.mtime) }}</dd>
        </div>
        <div class="flex items-start justify-between gap-4 px-3 py-2.5">
          <dt class="shrink-0 text-muted-foreground">Relative path</dt>
          <dd class="min-w-0 break-all text-right font-mono text-xs">{{ entry.path }}</dd>
        </div>
      </dl>
    </div>

    <template #footer>
      <div class="flex flex-wrap items-center justify-end gap-2">
        <Button variant="outline" @click="emit('close')">Close</Button>
        <a
          v-if="downloadEnabled && entry"
          :href="downloadUrl"
          download
          class="inline-flex h-10 items-center justify-center gap-2 whitespace-nowrap rounded-md bg-primary px-4 text-sm font-medium text-primary-foreground transition-colors hover:bg-primary/90 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background">
          <Download class="size-4" aria-hidden="true" />
          Download
        </a>
      </div>
    </template>
  </Modal>
</template>
