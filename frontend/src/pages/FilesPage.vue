<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import {
  ArrowDown,
  ArrowUp,
  ArrowUpDown,
  ChevronRight,
  Download,
  Eye,
  File,
  FileText,
  Folder,
  FolderOpen,
  FolderPlus,
  Image,
  Info,
  RefreshCw,
  Search,
  Upload
} from '@lucide/vue'
import { getDownloadUrl, getFiles, getStatus } from '@/api/client'
import type { FileEntryDto, FileFeatures } from '@/types'
import CreateFolderDialog from '@/components/CreateFolderDialog.vue'
import FileDetailsDialog from '@/components/FileDetailsDialog.vue'
import UploadDialog from '@/components/UploadDialog.vue'
import {
  Alert,
  AlertDescription,
  AlertTitle,
  Button,
  Input,
  Skeleton,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow
} from '@/components/ui'

type SortKey = 'name' | 'size' | 'mtime'

const route = useRoute()
const router = useRouter()

function normalizePath(value: unknown) {
  if (typeof value !== 'string') {
    return ''
  }
  return value.replace(/^\/+|\/+$/g, '')
}

const currentPath = ref(normalizePath(route.query.path))
const entries = ref<FileEntryDto[]>([])
const loading = ref(true)
const error = ref('')
const search = ref('')
const features = ref<FileFeatures>({
  download: true,
  details: true,
  upload: false,
  createFolder: true
})
const detailsEntry = ref<FileEntryDto | null>(null)
const uploadOpen = ref(false)
const createFolderOpen = ref(false)

const sortKey = ref<SortKey>('name')
const sortAsc = ref(true)
let requestId = 0

const isSearching = computed(() => search.value.trim().length > 0)
const hasActions = computed(() => features.value.download || features.value.details)

const actionButtonClass =
  'inline-flex shrink-0 cursor-pointer items-center justify-center rounded-md text-muted-foreground transition-colors hover:bg-accent hover:text-accent-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring'

const filtered = computed(() => {
  const query = search.value.trim().toLowerCase()
  const list = entries.value.filter(entry => !query || entry.name.toLowerCase().includes(query))
  return [...list].sort((a, b) => {
    let cmp = 0
    if (sortKey.value === 'name') {
      cmp = a.name.localeCompare(b.name)
    } else if (sortKey.value === 'size') {
      cmp = a.size - b.size
    } else {
      cmp = a.mtime - b.mtime
    }
    return sortAsc.value ? cmp : -cmp
  })
})

const breadcrumbs = computed(() => {
  const parts = currentPath.value.split('/').filter(Boolean)
  return parts.map((part, index) => ({
    label: part,
    path: parts.slice(0, index + 1).join('/')
  }))
})

async function load() {
  const id = ++requestId
  loading.value = true
  error.value = ''
  try {
    const response = await getFiles(currentPath.value)
    if (id === requestId) {
      entries.value = response.entries
    }
  } catch (e) {
    if (id === requestId) {
      error.value = e instanceof Error ? e.message : 'Failed to load files'
    }
  } finally {
    if (id === requestId) {
      loading.value = false
    }
  }
}

async function loadFeatures() {
  try {
    const status = await getStatus()
    features.value = status.features
  } catch {
    // keep defaults when status is unavailable
  }
}

watch(currentPath, (value) => {
  const query = value ? { path: value } : {}
  if (normalizePath(route.query.path) !== value) {
    router.replace({ query })
  }
  load()
})

watch(
  () => route.query.path,
  (value) => {
    const normalized = normalizePath(value)
    if (normalized !== currentPath.value) {
      currentPath.value = normalized
    }
  }
)

onMounted(() => {
  load()
  void loadFeatures()
})

function openDirectory(entry: FileEntryDto) {
  if (entry.isDirectory) {
    currentPath.value = entry.path
  }
}

function openDetails(entry: FileEntryDto) {
  detailsEntry.value = entry
}

function iconFor(entry: FileEntryDto) {
  if (entry.isDirectory) {
    return Folder
  }
  const ext = entry.name.split('.').pop()?.toLowerCase() ?? ''
  if (['png', 'jpg', 'jpeg', 'gif', 'svg', 'webp', 'ico'].includes(ext)) {
    return Image
  }
  if (['txt', 'md', 'json', 'js', 'ts', 'css', 'html', 'map'].includes(ext)) {
    return FileText
  }
  return File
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

function formatDate(mtime: number) {
  return new Date(mtime).toLocaleString()
}

function toggleSort(key: SortKey) {
  if (sortKey.value === key) {
    sortAsc.value = !sortAsc.value
  } else {
    sortKey.value = key
    sortAsc.value = true
  }
}

function sortIcon(key: SortKey) {
  if (sortKey.value !== key) {
    return ArrowUpDown
  }
  return sortAsc.value ? ArrowUp : ArrowDown
}

function ariaSort(key: SortKey) {
  if (sortKey.value !== key) {
    return 'none'
  }
  return sortAsc.value ? 'ascending' : 'descending'
}
</script>

<template>
  <div class="grid gap-4 sm:gap-6">
    <div class="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
      <nav class="no-scrollbar flex min-w-0 items-center gap-1 overflow-x-auto text-sm" aria-label="Breadcrumb">
        <button
          type="button"
          :class="[
            'shrink-0 cursor-pointer rounded-md px-2 py-1.5 font-medium transition-colors hover:bg-accent hover:text-accent-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring',
            currentPath === '' ? 'text-foreground' : 'text-muted-foreground'
          ]"
          :aria-current="currentPath === '' ? 'page' : undefined"
          @click="currentPath = ''">
          root
        </button>
        <template v-for="crumb in breadcrumbs" :key="crumb.path">
          <ChevronRight class="size-4 shrink-0 text-muted-foreground" aria-hidden="true" />
          <button
            type="button"
            :class="[
              'max-w-[10rem] shrink-0 cursor-pointer truncate rounded-md px-2 py-1.5 font-medium transition-colors hover:bg-accent hover:text-accent-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring',
              crumb.path === currentPath ? 'text-foreground' : 'text-muted-foreground'
            ]"
            :aria-current="crumb.path === currentPath ? 'page' : undefined"
            @click="currentPath = crumb.path">
            {{ crumb.label }}
          </button>
        </template>
      </nav>

      <div class="flex shrink-0 items-center gap-2">
        <div class="relative min-w-0 flex-1 sm:w-64 sm:flex-none">
          <Search
            class="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground"
            aria-hidden="true" />
          <Input
            v-model="search"
            type="search"
            aria-label="Search in this folder"
            placeholder="Search in this folder"
            class="pl-9" />
        </div>
        <Button
          v-if="features.createFolder"
          variant="outline"
          aria-label="Create new folder"
          title="New folder"
          @click="createFolderOpen = true">
          <FolderPlus class="size-4" aria-hidden="true" />
          <span class="hidden sm:inline">New folder</span>
        </Button>
        <Button
          v-if="features.upload"
          aria-label="Upload files to this folder"
          title="Upload files"
          @click="uploadOpen = true">
          <Upload class="size-4" aria-hidden="true" />
          <span class="hidden sm:inline">Upload</span>
        </Button>
        <Button
          variant="outline"
          size="icon"
          aria-label="Refresh folder"
          title="Refresh folder"
          :disabled="loading"
          @click="load">
          <RefreshCw class="size-4" :class="loading ? 'animate-spin' : ''" aria-hidden="true" />
        </Button>
      </div>
    </div>

    <Alert v-if="error" variant="destructive">
      <Info class="mt-0.5 size-5 shrink-0" aria-hidden="true" />
      <div class="min-w-0 flex-1">
        <AlertTitle>Failed to load files</AlertTitle>
        <AlertDescription class="mt-1">{{ error }}</AlertDescription>
        <Button variant="outline" size="sm" class="mt-3" @click="load">
          <RefreshCw class="size-4" aria-hidden="true" />
          Try again
        </Button>
      </div>
    </Alert>

    <div v-else-if="loading" class="grid gap-2" aria-hidden="true">
      <Skeleton v-for="index in 5" :key="index" class="h-14 w-full rounded-lg" />
    </div>

    <div
      v-else-if="filtered.length === 0"
      class="flex flex-col items-center justify-center gap-3 rounded-xl border border-dashed border-border bg-card/50 px-6 py-14 text-center">
      <span class="flex size-12 items-center justify-center rounded-full bg-muted text-muted-foreground">
        <FolderOpen class="size-6" aria-hidden="true" />
      </span>
      <div class="grid gap-1">
        <p class="text-sm font-medium">{{ isSearching ? 'No matching files' : 'This folder is empty' }}</p>
        <p class="text-sm text-muted-foreground">
          {{ isSearching ? 'Try a different search term.' : 'There are no files or folders to show here.' }}
        </p>
      </div>
    </div>

    <template v-else>
      <ul class="grid gap-2 md:hidden" aria-label="Files">
        <li v-for="entry in filtered" :key="entry.path">
          <button
            v-if="entry.isDirectory"
            type="button"
            class="flex min-h-14 w-full cursor-pointer items-center gap-3 rounded-xl border border-border bg-card px-3 py-2.5 text-left transition-colors hover:bg-muted/60 active:bg-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
            @click="openDirectory(entry)">
            <span class="flex size-10 shrink-0 items-center justify-center rounded-lg bg-primary/10 text-primary">
              <component :is="iconFor(entry)" class="size-5" aria-hidden="true" />
            </span>
            <span class="min-w-0 flex-1">
              <span class="block truncate text-sm font-medium">{{ entry.name }}</span>
              <span class="mt-0.5 block text-xs text-muted-foreground">{{ formatDate(entry.mtime) }}</span>
            </span>
            <ChevronRight class="size-4 shrink-0 text-muted-foreground" aria-hidden="true" />
          </button>
          <div v-else class="flex min-h-14 w-full items-center gap-3 rounded-xl border border-border bg-card px-3 py-2">
            <span class="flex size-10 shrink-0 items-center justify-center rounded-lg bg-muted text-muted-foreground">
              <component :is="iconFor(entry)" class="size-5" aria-hidden="true" />
            </span>
            <span class="min-w-0 flex-1">
              <span class="block truncate text-sm font-medium" :title="entry.name">{{ entry.name }}</span>
              <span class="mt-0.5 block text-xs text-muted-foreground">
                {{ formatSize(entry.size) }} · {{ formatDate(entry.mtime) }}
              </span>
            </span>
            <span v-if="hasActions" class="flex shrink-0 items-center gap-0.5">
              <a
                v-if="features.download"
                :href="getDownloadUrl(entry.path)"
                :class="[actionButtonClass, 'size-10']"
                :aria-label="'Download ' + entry.name"
                :title="'Download ' + entry.name"
                download>
                <Download class="size-4" aria-hidden="true" />
              </a>
              <button
                v-if="features.details"
                type="button"
                :class="[actionButtonClass, 'size-10']"
                :aria-label="'Details for ' + entry.name"
                :title="'Details for ' + entry.name"
                @click="openDetails(entry)">
                <Eye class="size-4" aria-hidden="true" />
              </button>
            </span>
          </div>
        </li>
      </ul>

      <div class="hidden md:block">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead :aria-sort="ariaSort('name')">
                <button
                  type="button"
                  class="inline-flex cursor-pointer items-center gap-1.5 rounded-md py-1 text-xs font-semibold uppercase tracking-wide text-muted-foreground transition-colors hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
                  @click="toggleSort('name')">
                  Name
                  <component :is="sortIcon('name')" class="size-3.5" aria-hidden="true" />
                </button>
              </TableHead>
              <TableHead :aria-sort="ariaSort('size')" class="w-28 sm:w-36">
                <div class="flex justify-end">
                  <button
                    type="button"
                    class="inline-flex cursor-pointer items-center gap-1.5 rounded-md py-1 text-xs font-semibold uppercase tracking-wide text-muted-foreground transition-colors hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
                    @click="toggleSort('size')">
                    Size
                    <component :is="sortIcon('size')" class="size-3.5" aria-hidden="true" />
                  </button>
                </div>
              </TableHead>
              <TableHead :aria-sort="ariaSort('mtime')" class="w-40 sm:w-56">
                <div class="flex justify-end">
                  <button
                    type="button"
                    class="inline-flex cursor-pointer items-center gap-1.5 rounded-md py-1 text-xs font-semibold uppercase tracking-wide text-muted-foreground transition-colors hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
                    @click="toggleSort('mtime')">
                    Modified
                    <component :is="sortIcon('mtime')" class="size-3.5" aria-hidden="true" />
                  </button>
                </div>
              </TableHead>
              <TableHead v-if="hasActions" class="w-px whitespace-nowrap text-right">
                <span class="sr-only">Actions</span>
              </TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            <TableRow v-for="entry in filtered" :key="entry.path">
              <TableCell class="max-w-0">
                <button
                  v-if="entry.isDirectory"
                  type="button"
                  class="flex max-w-full cursor-pointer items-center gap-2 rounded-md text-left font-medium text-primary transition-colors hover:text-primary/80 hover:underline focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
                  :title="entry.name"
                  @click="openDirectory(entry)">
                  <Folder class="size-4 shrink-0" aria-hidden="true" />
                  <span class="truncate">{{ entry.name }}</span>
                </button>
                <div v-else class="flex max-w-full items-center gap-2" :title="entry.name">
                  <component :is="iconFor(entry)" class="size-4 shrink-0 text-muted-foreground" aria-hidden="true" />
                  <span class="truncate">{{ entry.name }}</span>
                </div>
              </TableCell>
              <TableCell class="text-right tabular-nums text-muted-foreground">
                {{ entry.isDirectory ? '—' : formatSize(entry.size) }}
              </TableCell>
              <TableCell class="whitespace-nowrap text-right tabular-nums text-muted-foreground">
                {{ formatDate(entry.mtime) }}
              </TableCell>
              <TableCell v-if="hasActions" class="whitespace-nowrap text-right">
                <div v-if="!entry.isDirectory" class="flex items-center justify-end gap-0.5">
                  <a
                    v-if="features.download"
                    :href="getDownloadUrl(entry.path)"
                    :class="[actionButtonClass, 'size-9']"
                    :aria-label="'Download ' + entry.name"
                    :title="'Download ' + entry.name"
                    download>
                    <Download class="size-4" aria-hidden="true" />
                  </a>
                  <button
                    v-if="features.details"
                    type="button"
                    :class="[actionButtonClass, 'size-9']"
                    :aria-label="'Details for ' + entry.name"
                    :title="'Details for ' + entry.name"
                    @click="openDetails(entry)">
                    <Eye class="size-4" aria-hidden="true" />
                  </button>
                </div>
              </TableCell>
            </TableRow>
          </TableBody>
        </Table>
      </div>
    </template>

    <FileDetailsDialog
      :entry="detailsEntry"
      :download-enabled="features.download"
      @close="detailsEntry = null" />

    <UploadDialog
      :open="uploadOpen"
      :path="currentPath"
      @close="uploadOpen = false"
      @uploaded="load" />

    <CreateFolderDialog
      :open="createFolderOpen"
      :path="currentPath"
      @close="createFolderOpen = false"
      @created="load" />
  </div>
</template>
