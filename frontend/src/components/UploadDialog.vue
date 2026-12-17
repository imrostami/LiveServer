<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { CircleCheck, FileUp, Info, LoaderCircle, Upload } from '@lucide/vue'
import Modal from '@/components/Modal.vue'
import { Button } from '@/components/ui'
import { getUploadUrl } from '@/api/client'

type UploadStatus = 'queued' | 'uploading' | 'done' | 'error'

interface UploadItem {
  id: number
  file: File
  progress: number
  status: UploadStatus
  error?: string
}

const props = defineProps<{
  open: boolean
  path: string
}>()

const emit = defineEmits<{
  (e: 'close'): void
  (e: 'uploaded'): void
}>()

const items = ref<UploadItem[]>([])
const uploading = ref(false)
const dragging = ref(false)
const fileInput = ref<HTMLInputElement | null>(null)
let sequence = 0
let dragDepth = 0

const hasItems = computed(() => items.value.length > 0)
const completedCount = computed(
  () => items.value.filter((item) => item.status === 'done').length
)

watch(
  () => props.open,
  (open) => {
    if (open) {
      items.value = []
      uploading.value = false
      dragging.value = false
      dragDepth = 0
    }
  }
)

function requestClose() {
  if (!uploading.value) {
    emit('close')
  }
}

function onPick(event: Event) {
  const input = event.target as HTMLInputElement
  addFiles(input.files)
  input.value = ''
}

function onDragEnter() {
  dragDepth += 1
  dragging.value = true
}

function onDragLeave() {
  dragDepth = Math.max(0, dragDepth - 1)
  if (dragDepth === 0) {
    dragging.value = false
  }
}

function onDrop(event: DragEvent) {
  dragDepth = 0
  dragging.value = false
  addFiles(event.dataTransfer?.files ?? null)
}

function addFiles(list: FileList | File[] | null) {
  if (!list) {
    return
  }
  const incoming = Array.from(list)
  if (incoming.length === 0) {
    return
  }
  for (const file of incoming) {
    items.value.push({
      id: ++sequence,
      file,
      progress: 0,
      status: 'queued'
    })
  }
  void processQueue()
}

async function processQueue() {
  if (uploading.value) {
    return
  }
  uploading.value = true

  try {
    while (true) {
      const next = items.value.find((item) => item.status === 'queued')
      if (!next) {
        break
      }
      await uploadSingle(next)
    }
  } finally {
    uploading.value = false
  }

  if (
    items.value.length > 0 &&
    items.value.every((item) => item.status === 'done')
  ) {
    await new Promise((resolve) => setTimeout(resolve, 500))
    if (props.open) {
      emit('uploaded')
      emit('close')
    }
  }
}

function uploadSingle(item: UploadItem) {
  return new Promise<void>((resolve) => {
    const xhr = new XMLHttpRequest()
    xhr.open('POST', getUploadUrl(props.path, item.file.name))
    xhr.setRequestHeader('Content-Type', 'application/octet-stream')

    item.status = 'uploading'
    item.progress = 0

    xhr.upload.onprogress = (event) => {
      if (event.lengthComputable && event.total > 0) {
        item.progress = Math.min(100, Math.round((event.loaded / event.total) * 100))
      }
    }

    xhr.onload = () => {
      if (xhr.status >= 200 && xhr.status < 300) {
        item.progress = 100
        item.status = 'done'
      } else {
        item.status = 'error'
        item.error = readError(xhr)
      }
      resolve()
    }

    xhr.onerror = () => {
      item.status = 'error'
      item.error = 'Network error'
      resolve()
    }

    xhr.onabort = () => {
      item.status = 'error'
      item.error = 'Upload cancelled'
      resolve()
    }

    xhr.send(item.file)
  })
}

function readError(xhr: XMLHttpRequest) {
  try {
    const parsed = JSON.parse(xhr.responseText) as { error?: string }
    if (parsed.error) {
      return parsed.error
    }
  } catch {
    // fall through to status text
  }
  return xhr.status === 403
    ? 'Upload is disabled'
    : 'Request failed with status ' + xhr.status
}

function formatSize(bytes: number) {
  if (bytes < 1024) {
    return bytes + ' B'
  }
  if (bytes < 1024 * 1024) {
    return (bytes / 1024).toFixed(1) + ' KB'
  }
  if (bytes < 1024 * 1024 * 1024) {
    return (bytes / (1024 * 1024)).toFixed(1) + ' MB'
  }
  return (bytes / (1024 * 1024 * 1024)).toFixed(1) + ' GB'
}
</script>

<template>
  <Modal
    :open="open"
    title="Upload files"
    :description="'Upload to: ' + (path || 'root')"
    size="md"
    @close="requestClose">
    <div class="grid gap-4">
      <input
        ref="fileInput"
        type="file"
        multiple
        class="sr-only"
        aria-label="Choose files to upload"
        @change="onPick" />

      <div
        :class="[
          'flex flex-col items-center justify-center gap-3 rounded-xl border-2 border-dashed px-4 py-8 text-center transition-colors',
          dragging
            ? 'border-primary bg-primary/10'
            : 'border-border bg-background hover:border-primary/60'
        ]"
        @dragenter.prevent="onDragEnter"
        @dragover.prevent
        @dragleave.prevent="onDragLeave"
        @drop.prevent="onDrop">
        <span class="flex size-12 items-center justify-center rounded-full bg-primary/10 text-primary">
          <Upload class="size-6" aria-hidden="true" />
        </span>
        <div class="grid gap-1">
          <p class="text-sm font-medium">Drag and drop files here</p>
          <p class="text-sm text-muted-foreground">
            Upload starts right after you drop the files.
          </p>
        </div>
        <Button
          variant="outline"
          :disabled="uploading"
          @click="fileInput?.click()">
          <FileUp class="size-4" aria-hidden="true" />
          Choose files
        </Button>
      </div>

      <div v-if="hasItems" class="grid gap-2">
        <div class="flex items-center justify-between text-xs text-muted-foreground">
          <span>Files</span>
          <span class="tabular-nums">{{ completedCount }} / {{ items.length }} done</span>
        </div>
        <ul class="grid gap-2" aria-label="Upload queue">
          <li
            v-for="item in items"
            :key="item.id"
            class="grid gap-2 rounded-lg border border-border bg-background p-3">
            <div class="flex items-start justify-between gap-3">
              <div class="min-w-0">
                <p class="truncate text-sm font-medium" :title="item.file.name">
                  {{ item.file.name }}
                </p>
                <p class="mt-0.5 text-xs text-muted-foreground">
                  {{ formatSize(item.file.size) }}
                </p>
              </div>
              <span class="flex shrink-0 items-center gap-1.5 text-xs font-medium tabular-nums">
                <template v-if="item.status === 'done'">
                  <CircleCheck class="size-4 text-success" aria-hidden="true" />
                  <span class="text-success">Done</span>
                </template>
                <template v-else-if="item.status === 'uploading'">
                  <LoaderCircle class="size-4 animate-spin text-primary" aria-hidden="true" />
                  <span>{{ item.progress }}%</span>
                </template>
                <template v-else-if="item.status === 'error'">
                  <Info class="size-4 text-destructive" aria-hidden="true" />
                  <span class="text-destructive">Failed</span>
                </template>
                <template v-else>
                  <span class="text-muted-foreground">Queued</span>
                </template>
              </span>
            </div>
            <div
              class="h-1.5 overflow-hidden rounded-full bg-muted"
              role="progressbar"
              :aria-valuenow="item.progress"
              aria-valuemin="0"
              aria-valuemax="100"
              :aria-label="'Upload progress for ' + item.file.name">
              <div
                :class="[
                  'h-full rounded-full transition-all duration-200',
                  item.status === 'error'
                    ? 'bg-destructive'
                    : item.status === 'done'
                      ? 'bg-success'
                      : 'bg-primary'
                ]"
                :style="{ width: item.progress + '%' }" />
            </div>
            <p v-if="item.status === 'error' && item.error" class="text-xs text-destructive">
              {{ item.error }}
            </p>
          </li>
        </ul>
      </div>
    </div>

    <template #footer>
      <div class="flex items-center justify-end gap-2">
        <Button variant="outline" :disabled="uploading" @click="requestClose">
          {{ uploading ? 'Uploading…' : 'Close' }}
        </Button>
      </div>
    </template>
  </Modal>
</template>
